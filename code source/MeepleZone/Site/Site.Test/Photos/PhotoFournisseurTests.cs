using FluentAssertions;
using MeepleZone.Site.Photos;
using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Photos;

public class PhotoFournisseurTests
{
    // Limite publiée pour une photo : 5 Mo.
    private const int CinqMo = 5 * 1024 * 1024;

    private static readonly byte[] Image = [1, 2, 3];

    [Fact]
    public async Task Google_DemandeUneImagePlusGrandeAuServeurDePhotos()
    {
        // Arrange
        var serveur = new FauxServeur(Reponse(Image));
        var compte = CompteGoogle("https://lh3.googleusercontent.com/a/abc=s96-c");

        // Act
        var contenu = await Telecharger(serveur, "Google", compte, "jeton");

        // Assert
        contenu.Should().Equal(Image);
        serveur.Requete!.RequestUri!.AbsoluteUri.Should().Be("https://lh3.googleusercontent.com/a/abc=s512-c");
        serveur.Requete.Headers.Authorization.Should().BeNull();
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"picture":null}""")]
    [InlineData("""{"picture":"pas une adresse"}""")]
    [InlineData("""{"picture":"http://lh3.googleusercontent.com/a/abc"}""")]
    [InlineData("""{"picture":"https://exemple.ca/photo"}""")]
    [InlineData("""{"picture":"https://lh3.googleusercontent.com.exemple.ca/a"}""")]
    [InlineData("""{"picture":"https://lh3.googleusercontent.com:8443/a"}""")]
    public async Task Google_SansAdresseAcceptable_NeDemandeRien(string json)
    {
        // Arrange
        var serveur = new FauxServeur(Reponse(Image));

        // Act
        var contenu = await Telecharger(serveur, "Google", Json(json), "jeton");

        // Assert
        contenu.Should().BeNull();
        serveur.Requete.Should().BeNull();
    }

    [Fact]
    public async Task Microsoft_InterrogeGraphAvecLeJeton()
    {
        // Arrange
        var serveur = new FauxServeur(Reponse(Image));

        // Act
        var contenu = await Telecharger(serveur, "Microsoft", Json("{}"), "jeton");

        // Assert
        contenu.Should().Equal(Image);
        serveur.Requete!.RequestUri!.AbsoluteUri.Should().Be("https://graph.microsoft.com/v1.0/me/photo/$value");
        serveur.Requete.Headers.Authorization!.Scheme.Should().Be("Bearer");
        serveur.Requete.Headers.Authorization.Parameter.Should().Be("jeton");
    }

    [Theory]
    [InlineData("Microsoft", null)]
    [InlineData("Facebook", "jeton")]
    public async Task SansJetonOuFournisseurInconnu_NeDemandeRien(string fournisseur, string? jeton)
    {
        // Arrange
        var serveur = new FauxServeur(Reponse(Image));

        // Act
        var contenu = await Telecharger(serveur, fournisseur, Json("{}"), jeton);

        // Assert
        contenu.Should().BeNull();
        serveur.Requete.Should().BeNull();
    }

    [Fact]
    public async Task CompteSansPhoto_RetourneNull()
    {
        // Arrange
        var serveur = new FauxServeur(new HttpResponseMessage(HttpStatusCode.NotFound));

        // Act / Assert
        (await Telecharger(serveur, "Microsoft", Json("{}"), "jeton")).Should().BeNull();
    }

    [Fact]
    public async Task ErreurDuFournisseur_RemonteALAppelant()
    {
        // Arrange
        var serveur = new FauxServeur(new HttpResponseMessage(HttpStatusCode.InternalServerError));

        // Act
        var action = () => Telecharger(serveur, "Microsoft", Json("{}"), "jeton");

        // Assert
        await action.Should().ThrowAsync<HttpRequestException>();
    }

    [Theory]
    [InlineData(CinqMo, true)]
    [InlineData(CinqMo + 1, false)]
    public async Task PhotoAuDelaDeCinqMo_EstIgnoree(int taille, bool acceptee)
    {
        // Arrange
        var serveur = new FauxServeur(Reponse(new byte[taille]));

        // Act
        var contenu = await Telecharger(serveur, "Microsoft", Json("{}"), "jeton");

        // Assert
        (contenu is not null).Should().Be(acceptee);
    }

    [Fact]
    public async Task PhotoVide_RetourneNull()
    {
        // Arrange
        var serveur = new FauxServeur(Reponse([]));

        // Act / Assert
        (await Telecharger(serveur, "Microsoft", Json("{}"), "jeton")).Should().BeNull();
    }

    private static async Task<byte[]?> Telecharger(FauxServeur serveur, string fournisseur, JsonElement compte, string? jeton)
    {
        using var client = new HttpClient(serveur);

        return await PhotoFournisseur.TelechargerAsync(client, fournisseur, compte, jeton, TestContext.Current.CancellationToken);
    }

    private static JsonElement CompteGoogle(string adresse)
    {
        return JsonSerializer.SerializeToElement(new { picture = adresse });
    }

    private static JsonElement Json(string texte)
    {
        using var document = JsonDocument.Parse(texte);

        return document.RootElement.Clone();
    }

    private static HttpResponseMessage Reponse(byte[] contenu)
    {
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(contenu) };
    }

    private sealed class FauxServeur(HttpResponseMessage reponse) : HttpMessageHandler
    {
        public HttpRequestMessage? Requete { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requete = request;

            return Task.FromResult(reponse);
        }
    }
}
