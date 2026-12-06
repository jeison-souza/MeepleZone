using MeepleZone.Systeme.Courriel.Contrats;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;

namespace MeepleZone.Systeme.Courriel.Extensions;

public static class ServiceCollectionExtensions
{
    public const string CleApiResend = "Courriel:Resend:CleApi";
    public const string CleExpediteur = "Courriel:Expediteur";

    /// <summary>
    /// Choisit l'envoi (ADR 0018) : avec une clé (<c>Courriel:Resend:CleApi</c>), Resend; sans clé, le journal en
    /// développement et l'envoi indisponible ailleurs.
    /// </summary>
    public static ModeEnvoiCourriel ChoisirModeEnvoi(IConfiguration configuration, bool estDeveloppement)
    {
        if (!string.IsNullOrWhiteSpace(configuration[CleApiResend]))
        {
            return ModeEnvoiCourriel.Resend;
        }

        return estDeveloppement ? ModeEnvoiCourriel.Journal : ModeEnvoiCourriel.Indisponible;
    }

    /// <summary>
    /// Inscrit la rédaction des courriels et leur envoi, selon <see cref="ChoisirModeEnvoi"/>. Avec Resend,
    /// l'expéditeur (<c>Courriel:Expediteur</c>) est obligatoire.
    /// </summary>
    public static IServiceCollection AjouterCourriel(this IServiceCollection services, IConfiguration configuration, bool estDeveloppement)
    {
        services.AddSingleton<IRedacteurCourrielVerification, RedacteurCourrielVerification>();
        services.AddSingleton<IRedacteurCourrielAmitie, RedacteurCourrielAmitie>();

        switch (ChoisirModeEnvoi(configuration, estDeveloppement))
        {
            case ModeEnvoiCourriel.Resend:
                AjouterEnvoiResend(services, configuration);
                break;
            case ModeEnvoiCourriel.Journal:
                services.AddScoped<IEnvoiCourriel, EnvoiCourrielJournal>();
                break;
            default:
                services.AddScoped<IEnvoiCourriel, EnvoiCourrielIndisponible>();
                break;
        }

        return services;
    }

    private static void AjouterEnvoiResend(IServiceCollection services, IConfiguration configuration)
    {
        var cleApi = configuration[CleApiResend]!.Trim();
        var expediteur = configuration[CleExpediteur];
        if (string.IsNullOrWhiteSpace(expediteur))
        {
            throw new InvalidOperationException($"{CleExpediteur} est obligatoire quand {CleApiResend} est renseigné.");
        }

        services.AddSingleton(new ParametresResend(expediteur));
        // Dans Blazor Server, le client vit aussi longtemps que le circuit qui le détient : ce sont les connexions
        // qui sont renouvelées, pour suivre les changements de DNS.
        services.AddHttpClient<IEnvoiCourriel, EnvoiCourrielResend>(client =>
            {
                client.BaseAddress = new Uri("https://api.resend.com/");
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cleApi);
                // Resend refuse une requête sans en-tête User-Agent.
                client.DefaultRequestHeaders.UserAgent.ParseAdd("MeepleZone");
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(2) })
            .SetHandlerLifetime(Timeout.InfiniteTimeSpan);
    }
}
