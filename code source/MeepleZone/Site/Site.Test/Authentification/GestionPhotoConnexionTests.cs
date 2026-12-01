using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Site.Authentification;
using MeepleZone.Site.Authentification.PhotoConnexion;
using MeepleZone.Site.Photos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Authentification;

public class GestionPhotoConnexionTests
{
    private static readonly byte[] Image = [1, 2, 3];

    private static readonly AuthenticationScheme Schema = new("Microsoft", "Microsoft", typeof(MicrosoftAccountHandler));

    private readonly Guid _utilisateurId = Guid.NewGuid();

    private readonly Guid _connexionId = Guid.NewGuid();

    private readonly IDomaineCompte _domaine = A.Fake<IDomaineCompte>();

    private readonly PhotosEnAttente _attente = new(new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public void LireConnexion_NeReconnaitQueSonMarqueur()
    {
        var proprietes = new AuthenticationProperties();
        proprietes.Items[GestionPhotoConnexion.CleConnexion] = "pas un identifiant";

        GestionPhotoConnexion.LireConnexion(GestionPhotoConnexion.CreerProprietes(_connexionId)).Should().Be(_connexionId);
        GestionPhotoConnexion.LireConnexion(proprietes).Should().BeNull();
        GestionPhotoConnexion.LireConnexion(new AuthenticationProperties()).Should().BeNull();
        GestionPhotoConnexion.LireConnexion(null).Should().BeNull();
    }

    [Fact]
    public async Task Traiter_HorsDemandeDePhoto_NeFaitRien()
    {
        // Arrange
        var contexte = CreerContexteRetour(CreerContexteHttp(), new AuthenticationProperties());

        // Act
        await GestionPhotoConnexion.Traiter(contexte);

        // Assert
        contexte.Result.Should().BeNull();
        A.CallTo(_domaine).MustNotHaveHappened();
    }

    [Fact]
    public async Task Traiter_BonCompte_MetLaPhotoEnAttenteSansRienEnregistrer()
    {
        // Arrange
        VerificationRetourne(StatutVerificationConnexion.Correspond);

        // Act
        var http = await Parcourir(new FauxServeur());

        // Assert
        http.Response.Headers.Location.ToString().Should().Be("/profil?photo=prete&fournisseur=Microsoft");
        _attente.Prendre(_utilisateurId).Should().Equal(Image);
        _attente.Prendre(_utilisateurId).Should().BeNull();
        A.CallTo(() => _domaine.ModifierPhotoAsync(A<ModifierPhotoRequete>._)).MustNotHaveHappened();
        A.CallTo(() => _domaine.LierFournisseurAsync(A<LierFournisseurRequete>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(StatutVerificationConnexion.AutreCompte, "/profil?photo=autre-compte&fournisseur=Microsoft")]
    [InlineData(StatutVerificationConnexion.ConnexionIntrouvable, "/profil?photo=echec&fournisseur=Microsoft")]
    public async Task Traiter_ConnexionNonConfirmee_NeDemandePasLaPhoto(StatutVerificationConnexion statut, string attendu)
    {
        // Arrange
        VerificationRetourne(statut);
        var serveur = new FauxServeur();

        // Act
        var http = await Parcourir(serveur);

        // Assert
        http.Response.Headers.Location.ToString().Should().Be(attendu);
        serveur.Appels.Should().Be(0);
        _attente.Prendre(_utilisateurId).Should().BeNull();
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "/profil?photo=aucune&fournisseur=Microsoft")]
    [InlineData(HttpStatusCode.InternalServerError, "/profil?photo=echec&fournisseur=Microsoft")]
    public async Task Traiter_SansPhoto_RevientAuProfilAvecLaRaison(HttpStatusCode reponse, string attendu)
    {
        // Arrange
        VerificationRetourne(StatutVerificationConnexion.Correspond);

        // Act
        var http = await Parcourir(new FauxServeur(reponse));

        // Assert
        http.Response.Headers.Location.ToString().Should().Be(attendu);
        _attente.Prendre(_utilisateurId).Should().BeNull();
    }

    private void VerificationRetourne(StatutVerificationConnexion statut)
    {
        A.CallTo(() => _domaine.VerifierConnexionAsync(new VerifierConnexionRequete(_connexionId, "Microsoft", "id-externe")))
            .Returns(statut);
    }

    // Les deux crochets, dans l'ordre de la production : préparation avec le jeton, puis retour.
    private async Task<DefaultHttpContext> Parcourir(FauxServeur serveur)
    {
        var http = CreerContexteHttp();
        var proprietes = GestionPhotoConnexion.CreerProprietes(_connexionId);
        var options = new MicrosoftAccountOptions { Backchannel = new HttpClient(serveur) };
        using var jetons = JsonDocument.Parse("""{"access_token":"jeton"}""");
        using var compte = JsonDocument.Parse("{}");

        await GestionConnexionCompte.Traiter(new OAuthCreatingTicketContext(
            CreerPrincipalFournisseur(), proprietes, http, Schema, options, options.Backchannel,
            OAuthTokenResponse.Success(jetons), compte.RootElement));

        var retour = CreerContexteRetour(http, proprietes);
        await GestionPhotoConnexion.Traiter(retour);

        retour.Result!.Handled.Should().BeTrue();
        A.CallTo(() => _domaine.GererConnexionAsync(A<GererConnexionRequete>._)).MustNotHaveHappened();

        return http;
    }

    private DefaultHttpContext CreerContexteHttp()
    {
        var authentification = A.Fake<IAuthenticationService>();
        var cookie = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, _utilisateurId.ToString())], "test"));
        A.CallTo(() => authentification.AuthenticateAsync(A<HttpContext>._, CookieAuthenticationDefaults.AuthenticationScheme))
            .Returns(AuthenticateResult.Success(new AuthenticationTicket(cookie, CookieAuthenticationDefaults.AuthenticationScheme)));

        var services = new ServiceCollection()
            .AddSingleton(_domaine)
            .AddSingleton(authentification)
            .AddSingleton(_attente)
            .AddLogging()
            .BuildServiceProvider();

        return new DefaultHttpContext { RequestServices = services };
    }

    private static ClaimsPrincipal CreerPrincipalFournisseur()
    {
        return new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "id-externe")], "Microsoft"));
    }

    private static TicketReceivedContext CreerContexteRetour(HttpContext http, AuthenticationProperties proprietes)
    {
        var ticket = new AuthenticationTicket(CreerPrincipalFournisseur(), proprietes, "Microsoft");

        return new TicketReceivedContext(http, Schema, new MicrosoftAccountOptions(), ticket) { Properties = proprietes };
    }

    private sealed class FauxServeur(HttpStatusCode statut = HttpStatusCode.OK) : HttpMessageHandler
    {
        public int Appels { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Appels++;

            return Task.FromResult(new HttpResponseMessage(statut) { Content = new ByteArrayContent(Image) });
        }
    }
}
