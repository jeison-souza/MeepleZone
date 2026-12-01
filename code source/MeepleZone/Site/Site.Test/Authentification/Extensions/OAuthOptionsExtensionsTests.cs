using FluentAssertions;
using MeepleZone.Site.Authentification.Extensions;
using MeepleZone.Site.Authentification.PhotoConnexion;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using System;
using System.Collections.Generic;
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
        // Act
        var parametres = await Defier(schema, null);

        // Assert
        parametres["prompt"].Should().Equal("select_account");
        parametres.Should().NotContainKey("login_hint");
    }

    [Theory]
    [InlineData(GoogleDefaults.AuthenticationScheme)]
    [InlineData(MicrosoftAccountDefaults.AuthenticationScheme)]
    public async Task PhotoDUneConnexion_Defi_DesigneLeCompteSansImposerDeChoix(string schema)
    {
        // Act
        var parametres = await Defier(schema, GestionPhotoConnexion.CreerProprietes(Guid.NewGuid(), "personne@exemple.ca"));

        // Assert
        parametres.Should().NotContainKey("prompt");
        parametres["login_hint"].Should().Equal("personne@exemple.ca");
    }

    [Theory]
    [InlineData(GoogleDefaults.AuthenticationScheme)]
    [InlineData(MicrosoftAccountDefaults.AuthenticationScheme)]
    public async Task PhotoDUneConnexionSansCourriel_Defi_NAjouteRien(string schema)
    {
        // Act
        var parametres = await Defier(schema, GestionPhotoConnexion.CreerProprietes(Guid.NewGuid()));

        // Assert
        parametres.Should().NotContainKey("prompt");
        parametres.Should().NotContainKey("login_hint");
    }

    // Les vrais gestionnaires construisent l'adresse, sans aucun appel au fournisseur.
    private static async Task<Dictionary<string, StringValues>> Defier(string schema, AuthenticationProperties? proprietes)
    {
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

        await contexte.ChallengeAsync(schema, proprietes);

        var adresse = new Uri(contexte.Response.Headers.Location.ToString());

        return QueryHelpers.ParseQuery(adresse.Query);
    }
}
