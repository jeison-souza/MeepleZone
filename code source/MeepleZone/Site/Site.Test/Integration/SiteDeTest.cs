using MeepleZone.Site.BaseDonnees;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace MeepleZone.Site.Test.Integration;

/// <summary>
/// Le site complet, en mémoire, avec son vrai pipeline. Aucun service extérieur : l'environnement <c>Test</c> ne lit pas
/// les user-secrets et ne migre pas la base, les identifiants sont faux, la base est injoignable et tout appel à un
/// fournisseur d'identité échoue.
/// </summary>
public sealed class SiteDeTest : WebApplicationFactory<Program>
{
    /// <summary>
    /// Client en HTTPS qui ne suit pas les redirections : les tests vérifient chaque réponse.
    /// </summary>
    public HttpClient CreerClient(bool gererLesCookies = true)
    {
        return CreateClient(OptionsClient(gererLesCookies));
    }

    /// <summary>
    /// Les mêmes réglages de client, pour un site dérivé de celui-ci (<c>WithWebHostBuilder</c>).
    /// </summary>
    public static WebApplicationFactoryClientOptions OptionsClient(bool gererLesCookies = true)
    {
        return new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = gererLesCookies
        };
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(ConfigurationMigration.EnvironnementTest);

        // Ces valeurs l'emportent aussi sur les variables d'environnement du poste ou de l'intégration continue.
        builder.UseSetting("ConnectionStrings:MeepleZoneMigration", string.Empty);
        builder.UseSetting("ConnectionStrings:MeepleZone", "Host=127.0.0.1;Port=1;Database=test;Username=test;Password=test");
        builder.UseSetting("Courriel:Resend:CleApi", string.Empty);
        builder.UseSetting("Authentication:Google:ClientId", "faux-identifiant");
        builder.UseSetting("Authentication:Google:ClientSecret", "faux-secret");
        builder.UseSetting("Authentication:Microsoft:ClientId", "faux-identifiant");
        builder.UseSetting("Authentication:Microsoft:ClientSecret", "faux-secret");

        builder.ConfigureTestServices(services =>
        {
            // Clés en mémoire : les tests n'écrivent rien sur le disque.
            services.AddDataProtection().UseEphemeralDataProtectionProvider();

            services.PostConfigure<GoogleOptions>(
                GoogleDefaults.AuthenticationScheme, options => options.Backchannel = new HttpClient(new AppelInterdit()));
            services.PostConfigure<MicrosoftAccountOptions>(
                MicrosoftAccountDefaults.AuthenticationScheme, options => options.Backchannel = new HttpClient(new AppelInterdit()));
        });
    }

    private sealed class AppelInterdit : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException($"Les tests n'appellent aucun service extérieur : {request.RequestUri?.Host}.");
        }
    }
}
