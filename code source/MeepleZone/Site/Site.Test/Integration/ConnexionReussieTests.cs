using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Integration;

public class ConnexionReussieTests
{
    private const string DebutCookieSession = ".AspNetCore.Cookies=";

    [Theory]
    [InlineData("Google", "google-123")]
    [InlineData("Microsoft", "microsoft-123")]
    public async Task Connexion_CompteReconnu_TransmetLeCompteExterneEtRevientALaPageDemandee(string fournisseur, string identifiant)
    {
        // Arrange
        using var site = new SiteSimule();
        site.AccepterLaConnexion();

        // Act
        var reponse = await site.SeConnecterAsync(fournisseur, "?retour=%2Fma-collection");

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        reponse.Headers.Location!.OriginalString.Should().Be("/ma-collection");
        var attendue = new GererConnexionRequete(fournisseur, identifiant, "camille@exemple.test", "Camille Testeur", false);
        A.CallTo(() => site.Compte.GererConnexionAsync(attendue)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Connexion_CompteReconnu_LeCookiePorteLUtilisateurDuSite()
    {
        // Arrange
        using var site = new SiteSimule();
        site.AccepterLaConnexion();

        // Act
        var reponse = await site.SeConnecterAsync("Google", string.Empty);

        // Assert : l'identifiant du fournisseur est remplacé par celui du compte.
        var cookie = CookieDeSession(reponse)!.Split(';')[0][DebutCookieSession.Length..];
        var options = site.Application.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = options.TicketDataFormat.Unprotect(cookie)!.Principal;
        principal.FindAll(ClaimTypes.NameIdentifier).Select(c => c.Value).Should().Equal(site.Utilisateur.Id.ToString());
        principal.FindFirst(ClaimTypes.Name)!.Value.Should().Be("Camille Testeur");
        principal.FindFirst(ClaimTypes.Email)!.Value.Should().Be("camille@exemple.test");
        principal.FindFirst(ClaimTypes.Role)!.Value.Should().Be("membre");
    }

    // D-28 : chez Microsoft, « userPrincipalName » est un nom de connexion, pas un courriel.
    [Fact]
    public async Task Connexion_MicrosoftSansMail_NeTransmetAucunCourriel()
    {
        // Arrange
        using var site = new SiteSimule();
        site.AccepterLaConnexion();
        site.CompteMicrosoft = """{"id":"microsoft-123","displayName":"Camille Testeur","userPrincipalName":"camille@exemple.test"}""";

        // Act
        await site.SeConnecterAsync("Microsoft", string.Empty);

        // Assert
        var attendue = new GererConnexionRequete("Microsoft", "microsoft-123", null, "Camille Testeur", false);
        A.CallTo(() => site.Compte.GererConnexionAsync(attendue)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Connexion_CreationDemandee_LeTransmetAuDomaine()
    {
        // Arrange
        using var site = new SiteSimule();
        site.AccepterLaConnexion();

        // Act
        await site.SeConnecterAsync("Google", "?creation=true");

        // Assert
        A.CallTo(() => site.Compte.GererConnexionAsync(A<GererConnexionRequete>.That.Matches(r => r.ForcerCreation)))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Connexion_CompteProbable_ProposeLeChoixSansOuvrirDeSession()
    {
        // Arrange
        using var site = new SiteSimule();
        A.CallTo(() => site.Compte.GererConnexionAsync(A<GererConnexionRequete>._))
            .Returns(new GererConnexionReponse(StatutConnexion.CompteProbable, null));

        // Act
        var reponse = await site.SeConnecterAsync("Google", "?retour=%2Fma-collection");

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.Redirect);
        reponse.Headers.Location!.OriginalString
            .Should().Be("/connexion-requise?motif=compte-probable&fournisseur=Google&retour=%2Fma-collection");
        CookieDeSession(reponse).Should().BeNull();
    }

    private static string? CookieDeSession(HttpResponseMessage reponse)
    {
        return reponse.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.SingleOrDefault(c => c.StartsWith(DebutCookieSession))
            : null;
    }
}
