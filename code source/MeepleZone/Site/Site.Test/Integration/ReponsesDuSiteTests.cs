using FluentAssertions;
using MeepleZone.Site.Versionnage;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Integration;

public class ReponsesDuSiteTests(SiteDeTest site) : IClassFixture<SiteDeTest>
{
    [Fact]
    public async Task GetVersion_SansSession_RepondLeNumeroSansMiseEnCache()
    {
        // Arrange
        var client = site.CreerClient();
        var numeroAttendu = site.Services.GetRequiredService<InformationsVersion>().Numero;

        // Act
        var reponse = await client.GetAsync("/version", TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.OK);
        reponse.Content.Headers.ContentType!.MediaType.Should().Be("text/plain");
        reponse.Headers.CacheControl!.NoStore.Should().BeTrue();
        var corps = await reponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        corps.Should().Be(numeroAttendu);
    }

    [Fact]
    public async Task Get_PageInexistante_Repond404AvecLaPageIntrouvable()
    {
        // Arrange
        var client = site.CreerClient();

        // Act
        var reponse = await client.GetAsync("/page-inexistante", TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        reponse.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
    }

    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/connexion-requise", HttpStatusCode.OK)]
    [InlineData("/version", HttpStatusCode.OK)]
    [InlineData("/page-inexistante", HttpStatusCode.NotFound)]
    [InlineData("/profil", HttpStatusCode.Redirect)]
    public async Task Get_ToutesLesReponses_PortentLesEnTetesDeSecurite(string chemin, HttpStatusCode statutAttendu)
    {
        // Arrange
        var client = site.CreerClient();

        // Act
        var reponse = await client.GetAsync(chemin, TestContext.Current.CancellationToken);

        // Assert
        reponse.StatusCode.Should().Be(statutAttendu);
        reponse.Headers.GetValues("X-Content-Type-Options").Single().Should().Be("nosniff");
        reponse.Headers.GetValues("Referrer-Policy").Single().Should().Be("strict-origin-when-cross-origin");
    }
}
