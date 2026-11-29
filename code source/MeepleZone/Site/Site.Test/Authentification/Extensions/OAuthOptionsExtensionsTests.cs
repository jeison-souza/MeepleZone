using FluentAssertions;
using MeepleZone.Site.Authentification.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Authentification.Extensions;

public class OAuthOptionsExtensionsTests
{
    [Theory]
    [InlineData(GoogleDefaults.AuthenticationScheme)]
    [InlineData(MicrosoftAccountDefaults.AuthenticationScheme)]
    public async Task ProposerChoixDuCompte_Defi_DemandeAuFournisseurDeChoisirLeCompte(string schema)
    {
        // Arrange : les vrais gestionnaires construisent l'adresse, sans aucun appel au fournisseur.
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddAuthentication()
            .AddGoogle(options =>
            {
                options.ClientId = "client";
                options.ClientSecret = "secret";
                options.ProposerChoixDuCompte();
            })
            .AddMicrosoftAccount(options =>
            {
                options.ClientId = "client";
                options.ClientSecret = "secret";
                options.ProposerChoixDuCompte();
            });

        await using var fournisseur = services.BuildServiceProvider();
        await using var portee = fournisseur.CreateAsyncScope();
        var contexte = new DefaultHttpContext { RequestServices = portee.ServiceProvider };
        contexte.Request.Scheme = "https";
        contexte.Request.Host = new HostString("localhost");

        // Act
        await contexte.ChallengeAsync(schema);

        // Assert
        var adresse = new Uri(contexte.Response.Headers.Location.ToString());
        QueryHelpers.ParseQuery(adresse.Query)["prompt"].Should().Equal("select_account");
    }
}
