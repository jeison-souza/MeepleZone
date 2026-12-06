using FluentAssertions;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Integration;

public class ConnexionExterneTests(SiteDeTest site) : IClassFixture<SiteDeTest>
{
    [Theory]
    [InlineData("/profil", "/profil")]
    [InlineData("//exemple.com", "/")]
    [InlineData("https://exemple.com/page", "/")]
    public async Task GetConnexion_Retour_NeGardeQuUnCheminLocal(string retour, string retourAttendu)
    {
        // Arrange
        var client = site.CreerClient();

        // Act
        var etat = await DemarrerConnexion(client, $"/connexion/Google?retour={Uri.EscapeDataString(retour)}");

        // Assert
        var options = site.Services.GetRequiredService<IOptionsMonitor<GoogleOptions>>().Get(GoogleDefaults.AuthenticationScheme);
        options.StateDataFormat.Unprotect(etat)!.RedirectUri.Should().Be(retourAttendu);
    }

    [Theory]
    [InlineData("/connexion/Google", "/signin-google")]
    [InlineData("/connexion/Microsoft", "/signin-microsoft")]
    public async Task GetRetourFournisseur_AccesRefuse_RedirigeAvecLeMotifAnnulee(string depart, string retourFournisseur)
    {
        // Arrange
        var client = site.CreerClient();
        var etat = await DemarrerConnexion(client, depart);

        // Act
        var reponse = await client.GetAsync(
            $"{retourFournisseur}?error=access_denied&state={Uri.EscapeDataString(etat)}", TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        reponse.Headers.Location!.OriginalString.Should().Be("/connexion-requise?motif=annulee");
    }

    [Theory]
    [InlineData("/signin-google")]
    [InlineData("/signin-microsoft")]
    public async Task GetRetourFournisseur_EtatInvalide_RedirigeAvecLeMotifErreur(string retourFournisseur)
    {
        // Arrange
        var client = site.CreerClient();

        // Act
        var reponse = await client.GetAsync($"{retourFournisseur}?code=faux&state=faux", TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        reponse.Headers.Location!.OriginalString.Should().Be("/connexion-requise?motif=erreur");
    }

    [Fact]
    public async Task GetRetourFournisseur_SansLeCookieDeCorrelation_RedirigeAvecLeMotifErreur()
    {
        // Arrange : l'état est authentique, mais il revient dans un autre navigateur que celui qui l'a demandé.
        var etat = await DemarrerConnexion(site.CreerClient(), "/connexion/Google");
        var autreNavigateur = site.CreerClient();

        // Act
        var reponse = await autreNavigateur.GetAsync(
            $"/signin-google?code=faux&state={Uri.EscapeDataString(etat)}", TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        reponse.Headers.Location!.OriginalString.Should().Be("/connexion-requise?motif=erreur");
    }

    // Le site répond par une redirection vers le fournisseur; seule son adresse est lue, rien n'y est envoyé.
    internal static async Task<string> DemarrerConnexion(HttpClient client, string chemin)
    {
        var reponse = await client.GetAsync(chemin, TestContext.Current.CancellationToken);

        reponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        return QueryHelpers.ParseQuery(reponse.Headers.Location!.Query)["state"].ToString();
    }
}
