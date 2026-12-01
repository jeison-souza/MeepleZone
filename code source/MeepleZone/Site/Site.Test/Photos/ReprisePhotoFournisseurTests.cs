using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Site.Authentification;
using MeepleZone.Site.Authentification.Liaison;
using MeepleZone.Site.Photos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Http;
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

namespace MeepleZone.Site.Test.Photos;

public class ReprisePhotoFournisseurTests
{
    private static readonly byte[] Image = [1, 2, 3];

    [Fact]
    public async Task CompteSansPhoto_ReprendCelleDuFournisseur()
    {
        // Arrange
        var domaine = CreerDomaine(photoId: null);
        var serveur = new FauxServeur();
        var http = await Preparer(domaine, serveur);

        // Act
        await ReprisePhotoFournisseur.ReprendreSiAucuneAsync(http);

        // Assert
        A.CallTo(() => domaine.ModifierPhotoAsync(A<ModifierPhotoRequete>.That.Matches(r => r.Contenu.Length == Image.Length)))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task CompteAvecPhoto_NeDemandeRienAuFournisseur()
    {
        // Arrange
        var domaine = CreerDomaine(photoId: Guid.NewGuid());
        var serveur = new FauxServeur();
        var http = await Preparer(domaine, serveur);

        // Act
        await ReprisePhotoFournisseur.ReprendreSiAucuneAsync(http);

        // Assert
        serveur.Appels.Should().Be(0);
        A.CallTo(() => domaine.ModifierPhotoAsync(A<ModifierPhotoRequete>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task FournisseurEnErreur_NeFaitPasEchouerLAppelant()
    {
        // Arrange
        var domaine = CreerDomaine(photoId: null);
        var http = await Preparer(domaine, new FauxServeur(HttpStatusCode.InternalServerError));

        // Act
        var action = () => ReprisePhotoFournisseur.ReprendreSiAucuneAsync(http);

        // Assert
        await action.Should().NotThrowAsync();
        A.CallTo(() => domaine.ModifierPhotoAsync(A<ModifierPhotoRequete>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task RienDePrepare_NeFaitRien()
    {
        // Arrange
        var domaine = A.Fake<IDomaineCompte>();

        // Act
        await ReprisePhotoFournisseur.ReprendreSiAucuneAsync(CreerContexteHttp(domaine));

        // Assert
        A.CallTo(domaine).MustNotHaveHappened();
    }

    private static IDomaineCompte CreerDomaine(Guid? photoId)
    {
        var domaine = A.Fake<IDomaineCompte>();
        var profil = new ProfilDto("Nom", null, "CODE2345", VisibiliteCollection.Privee, false, photoId);

        A.CallTo(() => domaine.ObtenirProfilAsync(A<ObtenirProfilRequete>._)).Returns(profil);
        A.CallTo(() => domaine.ModifierPhotoAsync(A<ModifierPhotoRequete>._))
            .Returns(new ModifierPhotoReponse(StatutModificationPhoto.Modifiee, Guid.NewGuid()));

        return domaine;
    }

    private static DefaultHttpContext CreerContexteHttp(IDomaineCompte domaine)
    {
        var services = new ServiceCollection()
            .AddSingleton(domaine)
            .AddLogging()
            .BuildServiceProvider();

        return new DefaultHttpContext { RequestServices = services };
    }

    // Passe par le crochet réel, pendant une liaison : le document du fournisseur est libéré ensuite, comme en production.
    private static async Task<DefaultHttpContext> Preparer(IDomaineCompte domaine, FauxServeur serveur)
    {
        var http = CreerContexteHttp(domaine);
        var options = new MicrosoftAccountOptions { Backchannel = new HttpClient(serveur) };
        var schema = new AuthenticationScheme("Microsoft", "Microsoft", typeof(MicrosoftAccountHandler));
        using var reponseJeton = JsonDocument.Parse("""{"access_token":"jeton"}""");
        using var compte = JsonDocument.Parse("{}");
        var contexte = new OAuthCreatingTicketContext(
            new ClaimsPrincipal(new ClaimsIdentity()),
            GestionLiaisonCompte.CreerProprietes(),
            http,
            schema,
            options,
            options.Backchannel,
            OAuthTokenResponse.Success(reponseJeton),
            compte.RootElement);

        await GestionConnexionCompte.Traiter(contexte);

        return http;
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
