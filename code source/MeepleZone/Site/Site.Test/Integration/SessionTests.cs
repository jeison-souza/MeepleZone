using FluentAssertions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Integration;

public class SessionTests(SiteDeTest site) : IClassFixture<SiteDeTest>
{
    [Theory]
    [InlineData("/profil", "?retour=%2Fprofil")]
    [InlineData("/ma-collection", "?retour=%2Fma-collection")]
    [InlineData("/amis", "?retour=%2Famis")]
    public async Task Get_PageProtegeeSansSession_RedirigeVersConnexionRequiseAvecLeRetour(string page, string requeteAttendue)
    {
        // Arrange
        var client = site.CreerClient();

        // Act
        var reponse = await client.GetAsync(page, TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        reponse.Headers.Location!.AbsolutePath.Should().Be("/connexion-requise");
        reponse.Headers.Location.Query.Should().Be(requeteAttendue);
    }

    [Theory]
    [InlineData("/deconnexion")]
    [InlineData("/")]
    public async Task Post_SansJetonAntiforgery_Repond400(string chemin)
    {
        // Arrange
        var client = site.CreerClient();
        // Un champ est envoyé : un formulaire vide serait refusé faute de corps, avant la vérification du jeton.
        var formulaire = new FormUrlEncodedContent(new Dictionary<string, string> { ["champ"] = "valeur" });

        // Act
        var reponse = await client.PostAsync(chemin, formulaire, TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        reponse.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact]
    public async Task PostDeconnexion_AvecJetonAntiforgery_EffaceLeCookieEtRetourneALAccueil()
    {
        // Arrange
        var client = site.CreerClient(gererLesCookies: false);
        using var portee = site.Services.CreateScope();
        var contexte = new DefaultHttpContext { RequestServices = portee.ServiceProvider };
        contexte.Request.Scheme = "https";
        var jetons = portee.ServiceProvider.GetRequiredService<IAntiforgery>().GetAndStoreTokens(contexte);
        var cookie = contexte.Response.Headers.SetCookie.ToString().Split(';')[0];

        using var requete = new HttpRequestMessage(HttpMethod.Post, "/deconnexion")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string> { [jetons.FormFieldName] = jetons.RequestToken! })
        };
        requete.Headers.Add("Cookie", cookie);

        // Act
        var reponse = await client.SendAsync(requete, TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        reponse.Headers.Location!.OriginalString.Should().Be("/");
        reponse.Headers.GetValues("Set-Cookie").Should().ContainSingle(valeur => valeur.StartsWith(".AspNetCore.Cookies=;"));
    }
}
