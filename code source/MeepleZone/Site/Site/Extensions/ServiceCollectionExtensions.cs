using MeepleZone.Domaines.Amitie;
using MeepleZone.Domaines.Compte;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Net;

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
