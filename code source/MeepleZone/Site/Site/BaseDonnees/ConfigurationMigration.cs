using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System;

namespace MeepleZone.Site.BaseDonnees;

public static class ConfigurationMigration
{
    public const string NomChaine = "MeepleZoneMigration";

    /// <summary>
    /// Environnement des tests d'intégration : sans base de données et sans les secrets du poste (user-secrets).
    /// </summary>
    public const string EnvironnementTest = "Test";

    public static string? LireChaineConnexion(IConfiguration configuration, IHostEnvironment environnement)
    {
        var chaine = configuration.GetConnectionString(NomChaine);

        if (string.IsNullOrWhiteSpace(chaine))
        {
            if (environnement.IsDevelopment() || environnement.IsEnvironment(EnvironnementTest))
            {
                return null;
            }

            throw new InvalidOperationException($"ConnectionStrings:{NomChaine} manquant.");
        }

        return chaine;
    }
}
