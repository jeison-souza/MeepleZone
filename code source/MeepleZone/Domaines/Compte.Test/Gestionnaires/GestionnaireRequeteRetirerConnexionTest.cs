using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Gestionnaires;

public class GestionnaireRequeteRetirerConnexionTest : BaseTest<GestionnaireRequeteRetirerConnexion>
{
    private Fake<IDepotCompte> _depotCompte = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotCompte = CreerFausse<IDepotCompte>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        _utilisateurCourant.CallsTo(x => x.Id).Returns(Guid.CreateVersion7());
    }

    [Fact]
    public async Task TraiterAsync_EnToutTemps_DemanderLeRetraitPourLUtilisateurCourantSeulement()
    {
        // Arrange
        var utilisateurId = CreerFixture<Guid>();
        var connexionId = CreerFixture<Guid>();
        _utilisateurCourant.CallsTo(x => x.Id).Returns(utilisateurId);
        _depotCompte.CallsTo(x => x.RetirerIdentiteAsync(utilisateurId, connexionId)).Returns(ResultatRetraitIdentite.Retiree);

        // Act
        await InstanceTest.TraiterAsync(new RetirerConnexionRequete(connexionId));

        // Assert
        _depotCompte.CallsTo(x => x.RetirerIdentiteAsync(utilisateurId, connexionId)).MustHaveHappenedOnceExactly();
        _depotCompte.CallsTo(x => x.RetirerIdentiteAsync(A<Guid>._, A<Guid>._)).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData(ResultatRetraitIdentite.Retiree, StatutRetraitConnexion.Retiree)]
    [InlineData(ResultatRetraitIdentite.Introuvable, StatutRetraitConnexion.ConnexionIntrouvable)]
    [InlineData(ResultatRetraitIdentite.DerniereIdentite, StatutRetraitConnexion.DerniereConnexion)]
    [InlineData(ResultatRetraitIdentite.Conflit, StatutRetraitConnexion.Conflit)]
    public async Task TraiterAsync_SelonLeResultatDuDepot_RetournerLeStatut(ResultatRetraitIdentite resultat, StatutRetraitConnexion attendu)
    {
        // Arrange
        var requete = CreerFixture<RetirerConnexionRequete>();
        _depotCompte.CallsTo(x => x.RetirerIdentiteAsync(A<Guid>._, A<Guid>._)).Returns(resultat);

        // Act
        var result = await InstanceTest.TraiterAsync(requete);

        // Assert
        result.Statut.Should().Be(attendu);
    }

    [Fact]
    public async Task TraiterAsync_ResultatDuDepotInconnu_LancerUneExceptionOperationInvalide()
    {
        // Arrange
        _depotCompte.CallsTo(x => x.RetirerIdentiteAsync(A<Guid>._, A<Guid>._)).Returns((ResultatRetraitIdentite)99);

        // Act
        var action = () => InstanceTest.TraiterAsync(CreerFixture<RetirerConnexionRequete>());

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
    }
}
