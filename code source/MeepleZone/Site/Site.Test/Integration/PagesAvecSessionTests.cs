using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Domaines.Collection.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using System;
using System.Net;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Integration;

/// <summary>
/// Les pages protégées s'ouvrent avec une session et affichent ce que rend le domaine. Les domaines sont faux : les
/// requêtes à la base de données ne sont pas vérifiées ici.
/// </summary>
public class PagesAvecSessionTests
{
    [Fact]
    public async Task GetProfil_AvecSession_AfficheLeCodeDAmitie()
    {
        // Arrange
        using var site = new SiteSimule();
        A.CallTo(() => site.Compte.ObtenirProfilAsync(A<ObtenirProfilRequete>._))
            .Returns(new ProfilDto("Camille Testeur", null, "ABCD2345", VisibiliteCollection.Privee, false, null));
        A.CallTo(() => site.Compte.ListerConnexionsAsync(A<ListerConnexionsRequete>._))
            .Returns([new ConnexionDto(Guid.CreateVersion7(), "Google", null, DateTimeOffset.UtcNow)]);

        // Act
        var page = await OuvrirAvecSession(site, "/profil");

        // Assert
        page.Should().Contain("ABCD-2345");
    }

    [Fact]
    public async Task GetMaCollection_AvecSession_AfficheLesJeuxDeLaPersonne()
    {
        // Arrange
        using var site = new SiteSimule();
        var jeu = new ItemCollectionDto(
            Guid.CreateVersion7(), Guid.CreateVersion7(), 1995, null, null, null, 60, 90, 3, 4, 4, [], null,
            "Jeu de la collection", null, 0, "valide");
        A.CallTo(() => site.Collection.ListerModesJeuAsync(A<ListerModesJeuRequete>._)).Returns([]);
        A.CallTo(() => site.Collection.ListerMecaniquesAsync(A<ListerMecaniquesRequete>._)).Returns([]);
        A.CallTo(() => site.Collection.ListerCollectionAsync(A<ListerCollectionRequete>._))
            .Returns(new ListerCollectionReponse([jeu], 1));

        // Act
        var page = await OuvrirAvecSession(site, "/ma-collection");

        // Assert
        page.Should().Contain("Jeu de la collection");
    }

    [Fact]
    public async Task GetAmis_AvecSession_AfficheLesAmis()
    {
        // Arrange
        using var site = new SiteSimule();
        var ami = new AmiDto(Guid.CreateVersion7(), "Dominique Ami", DateTimeOffset.UtcNow, false, null);
        A.CallTo(() => site.Amitie.ListerAmisAsync(A<ListerAmisRequete>._)).Returns(new ListerAmisReponse([ami], 1));
        A.CallTo(() => site.Amitie.ListerDemandesRecuesAsync(A<ListerDemandesRecuesRequete>._))
            .Returns(new ListerDemandesRecuesReponse([], 0));
        A.CallTo(() => site.Amitie.ListerDemandesEnvoyeesAsync(A<ListerDemandesEnvoyeesRequete>._))
            .Returns(new ListerDemandesEnvoyeesReponse([], 0));

        // Act
        var page = await OuvrirAvecSession(site, "/amis");

        // Assert
        page.Should().Contain("Dominique Ami");
    }

    private static async Task<string> OuvrirAvecSession(SiteSimule site, string chemin)
    {
        site.AccepterLaConnexion();
        await site.SeConnecterAsync("Google", string.Empty);

        var reponse = await site.Client.GetAsync(chemin, TestContext.Current.CancellationToken);

        reponse.StatusCode.Should().Be(HttpStatusCode.OK);
        return await reponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }
}
