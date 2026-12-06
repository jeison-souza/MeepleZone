using MeepleZone.Domaines.Amitie;
using MeepleZone.Domaines.Compte;
using MeepleZone.Site.Courriels;
using MeepleZone.Systeme.Courriel;
using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.IO;
using System.Net;
using ExtensionsCourriel = MeepleZone.Systeme.Courriel.Extensions.ServiceCollectionExtensions;

namespace MeepleZone.Site.Extensions;

public static class ServiceCollectionExtensions
{
    public const string SectionEnTetesTransmis = "EnTetesTransmis";
    public const string SectionProtectionDonnees = "ProtectionDonnees";
    public const string SectionAmitie = "Amitie";
    public const string SectionVerificationCourriel = "VerificationCourriel";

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
    /// Inscrit le lien de vérification du courriel, sa page et les courriels (<c>AjouterCourriel</c>). L'adresse du
    /// site placée dans les liens des courriels, ceux des amitiés compris, vient de
    /// <c>VerificationCourriel:AdresseSite</c>; elle est obligatoire dès qu'un envoi est possible.
    /// </summary>
    public static IServiceCollection AjouterVerificationCourriel(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environnement)
    {
        var estDeveloppement = environnement.IsDevelopment();
        var envoiPossible = ExtensionsCourriel.ChoisirModeEnvoi(configuration, estDeveloppement) != ModeEnvoiCourriel.Indisponible;
        var adresseSite = envoiPossible || !string.IsNullOrWhiteSpace(configuration[$"{SectionVerificationCourriel}:AdresseSite"])
            ? LireAdresseSite(configuration)
            : null;

        services.AddSingleton(fournisseur => new LienVerificationCourriel(fournisseur.GetRequiredService<IDataProtectionProvider>(), adresseSite));
        services.AddSingleton<ILienVerificationCourriel>(fournisseur => fournisseur.GetRequiredService<LienVerificationCourriel>());
        services.AddScoped<VerificationCourrielParLien>();
        services.AddSingleton<ILiensAmitie>(new LiensAmitie(adresseSite));
        services.AjouterCourriel(configuration, estDeveloppement);

        return services;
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
    /// Lit les paramètres des amitiés (section <c>Amitie</c> : <c>LimiteDemandesEnvoyees</c>,
    /// <c>LimiteDemandesParJour</c> et <c>LimiteCourrielsParAdresse</c>). Les valeurs absentes sont celles du domaine.
    /// Une valeur inférieure à 1 empêche le démarrage.
    /// </summary>
    public static IServiceCollection ConfigurerParametresAmitie(this IServiceCollection services, IConfiguration configuration)
    {
        var defauts = new ParametresAmitie();

        services.AddSingleton(new ParametresAmitie
        {
            LimiteDemandesEnvoyees = LireLimite(configuration, nameof(ParametresAmitie.LimiteDemandesEnvoyees), defauts.LimiteDemandesEnvoyees),
            LimiteDemandesParJour = LireLimite(configuration, nameof(ParametresAmitie.LimiteDemandesParJour), defauts.LimiteDemandesParJour),
            LimiteCourrielsParAdresse = LireLimite(configuration, nameof(ParametresAmitie.LimiteCourrielsParAdresse), defauts.LimiteCourrielsParAdresse),
        });

        return services;
    }

    private static int LireLimite(IConfiguration configuration, string nom, int defaut)
    {
        var limite = configuration.GetValue<int?>($"{SectionAmitie}:{nom}") ?? defaut;
        if (limite < 1)
        {
            throw new InvalidOperationException($"{SectionAmitie}:{nom} doit valoir au moins 1.");
        }

        return limite;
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
    /// Ajoute l'attribut <c>Secure</c> au cookie antiforgery dès que la requête est en HTTPS (en production, grâce aux
    /// en-têtes transmis par le proxy inverse). Le framework ne l'ajoute pas par défaut. En développement sur HTTP, le
    /// cookie reste sans l'attribut et les formulaires continuent de fonctionner.
    /// </summary>
    public static IServiceCollection ConfigurerAntiforgery(this IServiceCollection services)
    {
        services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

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
