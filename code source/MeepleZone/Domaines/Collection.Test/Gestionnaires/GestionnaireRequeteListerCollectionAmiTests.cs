using AutoFixture;
using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Collection.Contrats.Enums;
using MeepleZone.Domaines.Collection.Contrats.Modeles;
using MeepleZone.Domaines.Collection.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Noyau;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Collection.Test.Gestionnaires;

public class GestionnaireRequeteListerCollectionAmiTests : BaseTest<GestionnaireRequeteListerCollectionAmi>
{
    private static readonly Guid MoiId = Guid.Parse("019a0000-0000-7000-8000-000000000001");

    private static readonly Guid AmiId = Guid.Parse("019a0000-0000-7000-8000-000000000002");

    private Fake<IDepotCollection> _depotCollection = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotCollection = CreerFausse<IDepotCollection>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        _utilisateurCourant.CallsTo(x => x.Id).Returns(MoiId);
    }

    [Fact]
    public async Task TraiterAsync_AccesRefuse_RetournerIndisponibleSansLireLaCollection()
    {
        // Arrange
        ConfigurerAcces(null);

        // Act
        var result = await InstanceTest.TraiterAsync(new ListerCollectionAmiRequete(AmiId, null, 1, 24));

        // Assert
        result.Statut.Should().Be(StatutCollectionAmi.Indisponible);
        result.NomAmi.Should().BeNull();
        result.Items.Should().BeEmpty();
        result.Total.Should().Be(0);
        _depotCollection
            .CallsTo(x => x.ListerPossessionsPartageesAsync(A<Guid>._, A<string?>._, A<FiltrePossessions?>._, A<int>._, A<int>._))
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_AccesPermis_RetournerLeNomLesJeuxEtLeTotal()
    {
        // Arrange
        var total = CreerFixture<int>();
        List<ResultatPossession> resultats = [.. Fixture.CreateMany<ResultatPossession>(2)];
        ConfigurerAcces("Camille");
        _depotCollection
            .CallsTo(x => x.ListerPossessionsPartageesAsync(AmiId, null, null, 0, 24))
            .Returns(new PageDeResultats<ResultatPossession>(resultats, total));

        // Act
        var result = await InstanceTest.TraiterAsync(new ListerCollectionAmiRequete(AmiId, null, 1, 24));

        // Assert
        result.Statut.Should().Be(StatutCollectionAmi.Disponible);
        result.NomAmi.Should().Be("Camille");
        result.Total.Should().Be(total);
        result.Items.Select(i => i.PossessionId).Should().Equal(resultats.Select(r => r.Possession.Id));
        result.Items.Select(i => i.Note).Should().Equal(resultats.Select(r => r.Possession.Note));
        result.Items.Select(i => i.Commentaire).Should().Equal(resultats.Select(r => r.Possession.Commentaire));
        result.Items.Select(i => i.PartiesJouees).Should().Equal(resultats.Select(r => r.Possession.PartiesJouees));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("   ", null)]
    [InlineData("  catan  ", "catan")]
    public async Task TraiterAsync_Recherche_NormaliserEtTransmettreLaPage(string? recherche, string? attendue)
    {
        // Arrange
        ConfigurerAcces("Camille");
        _depotCollection
            .CallsTo(x => x.ListerPossessionsPartageesAsync(AmiId, attendue, null, 48, 24))
            .Returns(new PageDeResultats<ResultatPossession>([], 0));

        // Act
        await InstanceTest.TraiterAsync(new ListerCollectionAmiRequete(AmiId, recherche, 3, 24));

        // Assert
        _depotCollection
            .CallsTo(x => x.ListerPossessionsPartageesAsync(AmiId, attendue, null, 48, 24))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task TraiterAsync_Filtre_LeTransmettreAuDepot()
    {
        // Arrange
        FiltrePossessions? filtreRecu = null;
        ConfigurerAcces("Camille");
        _depotCollection
            .CallsTo(x => x.ListerPossessionsPartageesAsync(A<Guid>._, A<string?>._, A<FiltrePossessions?>._, A<int>._, A<int>._))
            .Invokes((Guid _, string? _, FiltrePossessions? f, int _, int _) => filtreRecu = f)
            .Returns(new PageDeResultats<ResultatPossession>([], 0));
        var filtre = new FiltreCollection(4, null, 60, null, null, null, null, null);

        // Act
        await InstanceTest.TraiterAsync(new ListerCollectionAmiRequete(AmiId, null, 1, 24, filtre));

        // Assert
        filtreRecu.Should().NotBeNull();
        filtreRecu!.NombreJoueurs.Should().Be(4);
        filtreRecu.DureeMaxMinutes.Should().Be(60);
    }

    [Theory]
    [InlineData(0, 24)]
    [InlineData(1, 0)]
    [InlineData(1, Pagination.TaillePageMaximale + 1)]
    public async Task TraiterAsync_PageOuTaillePageHorsLimites_LeverArgumentOutOfRangeException(int page, int taillePage)
    {
        // Act
        var act = () => InstanceTest.TraiterAsync(new ListerCollectionAmiRequete(AmiId, null, page, taillePage));

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    private void ConfigurerAcces(string? nomAmi)
    {
        _depotCollection.CallsTo(x => x.TrouverNomAmiPartageantAsync(MoiId, AmiId)).Returns(Task.FromResult(nomAmi));
    }
}
