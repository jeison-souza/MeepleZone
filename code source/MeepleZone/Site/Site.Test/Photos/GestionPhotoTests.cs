using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Site.Photos;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Photos;

public class GestionPhotoTests
{
    private readonly IDomaineCompte _domaine = A.Fake<IDomaineCompte>();
    private readonly Guid _photoId = Guid.CreateVersion7();

    [Fact]
    public async Task Traiter_PhotoVisible_RepondLeContenuEnCachePriveDUnJourSansDevinerLeType()
    {
        // Arrange
        byte[] contenu = [1, 2, 3];
        A.CallTo(() => _domaine.ObtenirPhotoAsync(new ObtenirPhotoRequete(_photoId)))
            .Returns(Task.FromResult<PhotoDto?>(new PhotoDto(contenu, "image/webp")));
        using var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        using var corps = new MemoryStream();
        var contexte = new DefaultHttpContext { RequestServices = services };
        contexte.Response.Body = corps;

        // Act
        var resultat = await GestionPhoto.Traiter(_photoId, contexte.Response, _domaine);
        await resultat.ExecuteAsync(contexte);

        // Assert
        corps.ToArray().Should().Equal(contenu);
        contexte.Response.StatusCode.Should().Be(StatusCodes.Status200OK);
        contexte.Response.ContentType.Should().Be("image/webp");
        contexte.Response.Headers.CacheControl.ToString().Should().Be("private, max-age=86400");
        contexte.Response.Headers.XContentTypeOptions.ToString().Should().Be("nosniff");
    }

    [Fact]
    public async Task Traiter_PhotoInexistanteOuInterdite_Repond404SansMiseEnCache()
    {
        // Arrange
        A.CallTo(() => _domaine.ObtenirPhotoAsync(A<ObtenirPhotoRequete>._)).Returns(Task.FromResult<PhotoDto?>(null));
        using var services = new ServiceCollection().AddLogging().BuildServiceProvider();
        var contexte = new DefaultHttpContext { RequestServices = services };

        // Act
        var resultat = await GestionPhoto.Traiter(_photoId, contexte.Response, _domaine);
        await resultat.ExecuteAsync(contexte);

        // Assert
        contexte.Response.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        contexte.Response.Headers.CacheControl.ToString().Should().BeEmpty();
    }

    [Fact]
    public void Adresse_CorrespondALaRoute()
    {
        // Act
        var adresse = GestionPhoto.Adresse(Guid.Parse("0192f0c1-2b3a-7c4d-9e5f-0123456789ab"));

        // Assert
        adresse.Should().Be("/photos/0192f0c1-2b3a-7c4d-9e5f-0123456789ab");
        GestionPhoto.Route.Should().Be("/photos/{photoId:guid}");
    }
}
