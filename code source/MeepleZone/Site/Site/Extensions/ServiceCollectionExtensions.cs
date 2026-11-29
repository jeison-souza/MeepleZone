using MeepleZone.Domaines.Amitie;
using MeepleZone.Domaines.Compte;
using MeepleZone.Site.Courriels;
using MeepleZone.Systeme.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;

namespace MeepleZone.Site.Extensions;

public static class ServiceCollectionExtensions
{
    public const string SectionEnTetesTransmis = "EnTetesTransmis";
    public const string SectionProtectionDonnees = "ProtectionDonnees";
    public const string SectionAmitie = "Amitie";
    public const string SectionVerificationCourriel = "VerificationCourriel";
    public const string CleApiResend = "Courriel:Resend:CleApi";
    public const string CleExpediteurCourriel = "Courriel:Expediteur";

    /// <summary>
    /// Lit les paramètres de la vérification du courriel (section <c>VerificationCourriel</c>). Les valeurs absentes
    /// sont celles du domaine. Une durée ou un nombre nul ou négatif empêche le démarrage.
    /// </summary>
    public static IServiceCollection ConfigurerParametresVerificationCourriel(this IServiceCollection services, IConfiguration configuration)
    {
        var parametres = configuration.GetSection(SectionVerificationCourriel).Get<ParametresVerificationCourriel>()
            ?? new ParametresVerificationCourriel();

        if (parametres.DureeValidite <= TimeSpan.Zero
            || parametres.IntervalleMinimal <= TimeSpan.Zero
            || parametres.MaximumParCompte < 1
            || parametres.MaximumParAdresse < 1)
        {
            throw new InvalidOperationException($"{SectionVerificationCourriel} : les durées et les maximums doivent être positifs.");
        }

        services.AddSingleton(parametres);

        return services;
    }

    /// <summary>
    /// Inscrit le lien de vérification du courriel et son envoi (ADR 0018). Avec une clé
    /// (<c>Courriel:Resend:CleApi</c>), le courriel part par Resend, avec l'expéditeur lu dans
    /// <c>Courriel:Expediteur</c>. Sans clé, le lien est écrit dans le journal en développement; ailleurs, l'envoi
    /// n'est pas disponible. L'adresse du site placée dans le lien vient de <c>VerificationCourriel:AdresseSite</c>
    /// (jamais de la requête, qu'un tiers peut forger).
    /// </summary>
    public static IServiceCollection AjouterVerificationCourriel(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environnement)
    {
        services.AddSingleton<LienVerificationCourriel>();
        services.AddScoped<VerificationCourrielParLien>();

        var cleApi = configuration[CleApiResend];
        if (!string.IsNullOrWhiteSpace(cleApi))
        {
            AjouterEnvoiResend(services, configuration, cleApi.Trim());
        }
        else if (environnement.IsDevelopment())
        {
            var adresseSite = LireAdresseSite(configuration);
            services.AddScoped<IEnvoiCourrielVerification>(fournisseur => new EnvoiCourrielVerificationJournal(
                fournisseur.GetRequiredService<LienVerificationCourriel>(),
                adresseSite,
                fournisseur.GetRequiredService<ILogger<EnvoiCourrielVerificationJournal>>()));
        }
        else
        {
            services.AddScoped<IEnvoiCourrielVerification, EnvoiCourrielVerificationIndisponible>();
        }

        return services;
    }

    private static void AjouterEnvoiResend(IServiceCollection services, IConfiguration configuration, string cleApi)
    {
        var expediteur = configuration[CleExpediteurCourriel];
        if (string.IsNullOrWhiteSpace(expediteur))
        {
            throw new InvalidOperationException($"{CleExpediteurCourriel} est obligatoire quand {CleApiResend} est renseigné.");
        }

        services.AddSingleton(new ParametresEnvoiCourriel(expediteur, LireAdresseSite(configuration)));
        services.AddHttpClient<IEnvoiCourrielVerification, EnvoiCourrielVerificationResend>(client =>
            {
                client.BaseAddress = new Uri("https://api.resend.com/");
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cleApi);
                // Resend refuse une requête sans en-tête User-Agent.
                client.DefaultRequestHeaders.UserAgent.ParseAdd("MeepleZone");
            })
            // Dans Blazor Server, le client vit aussi longtemps que le circuit qui le détient : ce sont les connexions
            // qui sont renouvelées, pour suivre les changements de DNS.
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) })
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan);
    }

    private static Uri LireAdresseSite(IConfiguration configuration)
    {
        var cle = $"{SectionVerificationCourriel}:AdresseSite";
        if (!Uri.TryCreate(configuration[cle], UriKind.Absolute, out var adresseSite)
            || (adresseSite.Scheme != Uri.UriSchemeHttps && adresseSite.Scheme != Uri.UriSchemeHttp))
        {
            throw new InvalidOperationException($"{cle} doit être l'adresse du site, en http ou en https.");
        }

        return adresseSite;
    }

    /// <summary>
    /// Lit les paramètres des amitiés (<c>Amitie:LimiteDemandesEnvoyees</c>). Sans valeur, celle du domaine s'applique.
    /// Une valeur inférieure à 1 empêche le démarrage.
    /// </summary>
    public static IServiceCollection ConfigurerParametresAmitie(this IServiceCollection services, IConfiguration configuration)
    {
        var limite = configuration.GetValue<int?>($"{SectionAmitie}:{nameof(ParametresAmitie.LimiteDemandesEnvoyees)}");
        if (limite < 1)
        {
            throw new InvalidOperationException($"{SectionAmitie}:{nameof(ParametresAmitie.LimiteDemandesEnvoyees)} doit valoir au moins 1.");
        }

        services.AddSingleton(limite is int valeur ? new ParametresAmitie { LimiteDemandesEnvoyees = valeur } : new ParametresAmitie());

        return services;
    }

    /// <summary>
    /// Fait confiance aux en-têtes <c>X-Forwarded-For</c> et <c>X-Forwarded-Proto</c> seulement quand ils viennent
    /// d'un proxy inverse déclaré (<c>EnTetesTransmis:Proxys</c> pour des adresses, <c>EnTetesTransmis:Reseaux</c> pour
    /// des plages CIDR). Sans cela, derrière le proxy, l'application croit être en HTTP et construit des adresses de
    /// rappel de connexion en <c>http://</c>. Sans proxy déclaré, seules les valeurs par défaut du framework
    /// (boucle locale) s'appliquent.
    /// </summary>
    public static IServiceCollection ConfigurerEnTetesTransmis(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionEnTetesTransmis);
        var proxys = section.GetSection("Proxys").Get<string[]>() ?? [];
        var reseaux = section.GetSection("Reseaux").Get<string[]>() ?? [];

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            if (proxys.Length == 0 && reseaux.Length == 0)
            {
                return;
            }

            // Seuls les proxys déclarés sont crus : on retire les valeurs par défaut.
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();

            foreach (var proxy in proxys)
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }

            foreach (var reseau in reseaux)
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(reseau));
            }
        });

        return services;
    }

    /// <summary>
    /// Garde les clés de protection des données (cookie de connexion, jeton antiforgery) dans un dossier quand
    /// <c>ProtectionDonnees:Repertoire</c> est renseigné. Sans dossier persistant, chaque redémarrage du conteneur
    /// génère de nouvelles clés : les cookies existants deviennent illisibles et tout le monde est déconnecté.
    /// </summary>
    public static IServiceCollection ConfigurerProtectionDonnees(this IServiceCollection services, IConfiguration configuration)
    {
        var repertoire = configuration[$"{SectionProtectionDonnees}:Repertoire"];

        var constructeur = services.AddDataProtection().SetApplicationName("MeepleZone");

        if (!string.IsNullOrWhiteSpace(repertoire))
        {
            constructeur.PersistKeysToFileSystem(new DirectoryInfo(repertoire));
        }

        return services;
    }
}
