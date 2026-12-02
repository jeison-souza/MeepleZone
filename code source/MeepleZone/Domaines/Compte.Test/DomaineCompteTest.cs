using AutoFixture;
using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test;

public class DomaineCompteTest : BaseTest<DomaineCompte>
{
    private Fake<IGestionnaireRequete<GererConnexionReponse, GererConnexionRequete>> _gestionnaireGererConnexion = null!;

    private Fake<IGestionnaireRequete<IReadOnlyList<ConnexionDto>, ListerConnexionsRequete>> _gestionnaireListerConnexions = null!;

    private Fake<IGestionnaireRequete<LierFournisseurReponse, LierFournisseurRequete>> _gestionnaireLierFournisseur = null!;

    private Fake<IGestionnaireRequete<ProfilDto?, ObtenirProfilRequete>> _gestionnaireObtenirProfil = null!;

    private Fake<IGestionnaireRequete<SupprimerCompteReponse, SupprimerCompteRequete>> _gestionnaireSupprimerCompte = null!;

    private Fake<IGestionnaireRequete<ModifierVisibiliteReponse, ModifierVisibiliteRequete>> _gestionnaireModifierVisibilite = null!;

    private Fake<IGestionnaireRequete<RegenererCodeAmitieReponse, RegenererCodeAmitieRequete>> _gestionnaireRegenererCodeAmitie = null!;

    private Fake<IGestionnaireRequete<EnregistrerCourrielReponse, EnregistrerCourrielRequete>> _gestionnaireEnregistrerCourriel = null!;

    private Fake<IGestionnaireRequete<DemanderVerificationCourrielReponse, DemanderVerificationCourrielRequete>> _gestionnaireDemanderVerification = null!;

    private Fake<IGestionnaireRequete<ConfirmerCourrielReponse, ConfirmerCourrielRequete>> _gestionnaireConfirmerCourriel = null!;

    private Fake<IGestionnaireRequete<ModifierNomAffichageReponse, ModifierNomAffichageRequete>> _gestionnaireModifierNomAffichage = null!;

    private Fake<IGestionnaireRequete<ModifierPhotoReponse, ModifierPhotoRequete>> _gestionnaireModifierPhoto = null!;

    private Fake<IGestionnaireRequete<PhotoDto?, ObtenirPhotoRequete>> _gestionnaireObtenirPhoto = null!;

    private Fake<IGestionnaireRequete<RetirerConnexionReponse, RetirerConnexionRequete>> _gestionnaireRetirerConnexion = null!;

    private Fake<IGestionnaireRequete<RetirerPhotoReponse, RetirerPhotoRequete>> _gestionnaireRetirerPhoto = null!;

    private Fake<IGestionnaireRequete<StatutVerificationConnexion, VerifierConnexionRequete>> _gestionnaireVerifierConnexion = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _gestionnaireVerifierConnexion = CreerFausse<IGestionnaireRequete<StatutVerificationConnexion, VerifierConnexionRequete>>();
        _gestionnaireModifierNomAffichage = CreerFausse<IGestionnaireRequete<ModifierNomAffichageReponse, ModifierNomAffichageRequete>>();
        _gestionnaireModifierPhoto = CreerFausse<IGestionnaireRequete<ModifierPhotoReponse, ModifierPhotoRequete>>();
        _gestionnaireObtenirPhoto = CreerFausse<IGestionnaireRequete<PhotoDto?, ObtenirPhotoRequete>>();
        _gestionnaireRetirerConnexion = CreerFausse<IGestionnaireRequete<RetirerConnexionReponse, RetirerConnexionRequete>>();
        _gestionnaireRetirerPhoto = CreerFausse<IGestionnaireRequete<RetirerPhotoReponse, RetirerPhotoRequete>>();
        _gestionnaireConfirmerCourriel = CreerFausse<IGestionnaireRequete<ConfirmerCourrielReponse, ConfirmerCourrielRequete>>();
        _gestionnaireDemanderVerification = CreerFausse<IGestionnaireRequete<DemanderVerificationCourrielReponse, DemanderVerificationCourrielRequete>>();
        _gestionnaireEnregistrerCourriel = CreerFausse<IGestionnaireRequete<EnregistrerCourrielReponse, EnregistrerCourrielRequete>>();
        _gestionnaireModifierVisibilite = CreerFausse<IGestionnaireRequete<ModifierVisibiliteReponse, ModifierVisibiliteRequete>>();
        _gestionnaireRegenererCodeAmitie = CreerFausse<IGestionnaireRequete<RegenererCodeAmitieReponse, RegenererCodeAmitieRequete>>();
        _gestionnaireSupprimerCompte = CreerFausse<IGestionnaireRequete<SupprimerCompteReponse, SupprimerCompteRequete>>();
        _gestionnaireObtenirProfil = CreerFausse<IGestionnaireRequete<ProfilDto?, ObtenirProfilRequete>>();
        _gestionnaireLierFournisseur = CreerFausse<IGestionnaireRequete<LierFournisseurReponse, LierFournisseurRequete>>();
        _gestionnaireGererConnexion = CreerFausse<IGestionnaireRequete<GererConnexionReponse, GererConnexionRequete>>();
        _gestionnaireListerConnexions = CreerFausse<IGestionnaireRequete<IReadOnlyList<ConnexionDto>, ListerConnexionsRequete>>();
    }

    [Fact]
    public async Task ConfirmerCourrielAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<ConfirmerCourrielRequete>();
        var reponseAttendue = CreerFixture<ConfirmerCourrielReponse>();
        _gestionnaireConfirmerCourriel.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.ConfirmerCourrielAsync(requete);

        // Assert
        _gestionnaireConfirmerCourriel.CallsTo(g => g.TraiterAsync(A<ConfirmerCourrielRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task DemanderVerificationCourrielAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<DemanderVerificationCourrielRequete>();
        var reponseAttendue = CreerFixture<DemanderVerificationCourrielReponse>();
        _gestionnaireDemanderVerification.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.DemanderVerificationCourrielAsync(requete);

        // Assert
        _gestionnaireDemanderVerification.CallsTo(g => g.TraiterAsync(A<DemanderVerificationCourrielRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task EnregistrerCourrielAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<EnregistrerCourrielRequete>();
        var reponseAttendue = CreerFixture<EnregistrerCourrielReponse>();
        _gestionnaireEnregistrerCourriel.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.EnregistrerCourrielAsync(requete);

        // Assert
        _gestionnaireEnregistrerCourriel.CallsTo(g => g.TraiterAsync(A<EnregistrerCourrielRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task GererConnexionAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<GererConnexionRequete>();
        var reponseAttendue = CreerFixture<GererConnexionReponse>();
        _gestionnaireGererConnexion.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.GererConnexionAsync(requete);

        // Assert
        _gestionnaireGererConnexion.CallsTo(g => g.TraiterAsync(A<GererConnexionRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task LierFournisseurAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<LierFournisseurRequete>();
        var reponseAttendue = CreerFixture<LierFournisseurReponse>();
        _gestionnaireLierFournisseur.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.LierFournisseurAsync(requete);

        // Assert
        _gestionnaireLierFournisseur.CallsTo(g => g.TraiterAsync(A<LierFournisseurRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task ObtenirProfilAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<ObtenirProfilRequete>();
        var reponseAttendue = CreerFixture<ProfilDto>();
        _gestionnaireObtenirProfil.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.ObtenirProfilAsync(requete);

        // Assert
        _gestionnaireObtenirProfil.CallsTo(g => g.TraiterAsync(A<ObtenirProfilRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task RetirerConnexionAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<RetirerConnexionRequete>();
        var reponseAttendue = CreerFixture<RetirerConnexionReponse>();
        _gestionnaireRetirerConnexion.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.RetirerConnexionAsync(requete);

        // Assert
        _gestionnaireRetirerConnexion.CallsTo(g => g.TraiterAsync(A<RetirerConnexionRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task ModifierNomAffichageAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<ModifierNomAffichageRequete>();
        var reponseAttendue = CreerFixture<ModifierNomAffichageReponse>();
        _gestionnaireModifierNomAffichage.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.ModifierNomAffichageAsync(requete);

        // Assert
        _gestionnaireModifierNomAffichage.CallsTo(g => g.TraiterAsync(A<ModifierNomAffichageRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task ModifierVisibiliteAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<ModifierVisibiliteRequete>();
        var reponseAttendue = CreerFixture<ModifierVisibiliteReponse>();
        _gestionnaireModifierVisibilite.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.ModifierVisibiliteAsync(requete);

        // Assert
        _gestionnaireModifierVisibilite.CallsTo(g => g.TraiterAsync(A<ModifierVisibiliteRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task RegenererCodeAmitieAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<RegenererCodeAmitieRequete>();
        var reponseAttendue = CreerFixture<RegenererCodeAmitieReponse>();
        _gestionnaireRegenererCodeAmitie.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.RegenererCodeAmitieAsync(requete);

        // Assert
        _gestionnaireRegenererCodeAmitie.CallsTo(g => g.TraiterAsync(A<RegenererCodeAmitieRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task SupprimerCompteAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<SupprimerCompteRequete>();
        var reponseAttendue = CreerFixture<SupprimerCompteReponse>();
        _gestionnaireSupprimerCompte.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.SupprimerCompteAsync(requete);

        // Assert
        _gestionnaireSupprimerCompte.CallsTo(g => g.TraiterAsync(A<SupprimerCompteRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task ModifierPhotoAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<ModifierPhotoRequete>();
        var reponseAttendue = CreerFixture<ModifierPhotoReponse>();
        _gestionnaireModifierPhoto.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.ModifierPhotoAsync(requete);

        // Assert
        _gestionnaireModifierPhoto.CallsTo(g => g.TraiterAsync(A<ModifierPhotoRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task ObtenirPhotoAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<ObtenirPhotoRequete>();
        var reponseAttendue = CreerFixture<PhotoDto>();
        _gestionnaireObtenirPhoto.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.ObtenirPhotoAsync(requete);

        // Assert
        _gestionnaireObtenirPhoto.CallsTo(g => g.TraiterAsync(A<ObtenirPhotoRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task RetirerPhotoAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<RetirerPhotoRequete>();
        var reponseAttendue = CreerFixture<RetirerPhotoReponse>();
        _gestionnaireRetirerPhoto.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.RetirerPhotoAsync(requete);

        // Assert
        _gestionnaireRetirerPhoto.CallsTo(g => g.TraiterAsync(A<RetirerPhotoRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }

    [Fact]
    public async Task VerifierConnexionAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<VerifierConnexionRequete>();
        _gestionnaireVerifierConnexion.CallsTo(g => g.TraiterAsync(requete))
            .Returns(StatutVerificationConnexion.AutreCompte);

        // Act
        var result = await InstanceTest.VerifierConnexionAsync(requete);

        // Assert
        _gestionnaireVerifierConnexion.CallsTo(g => g.TraiterAsync(A<VerifierConnexionRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().Be(StatutVerificationConnexion.AutreCompte);
    }

    [Fact]
    public async Task ListerConnexionsAsync_EnToutTemps_DeleguerAuGestionnaireEtRetournerSaReponse()
    {
        // Arrange
        var requete = CreerFixture<ListerConnexionsRequete>();
        IReadOnlyList<ConnexionDto> reponseAttendue = [.. Fixture.CreateMany<ConnexionDto>(2)];
        _gestionnaireListerConnexions.CallsTo(g => g.TraiterAsync(requete))
            .Returns(reponseAttendue);

        // Act
        var result = await InstanceTest.ListerConnexionsAsync(requete);

        // Assert
        _gestionnaireListerConnexions.CallsTo(g => g.TraiterAsync(A<ListerConnexionsRequete>._))
            .MustHaveHappenedOnceExactly();
        result.Should().BeSameAs(reponseAttendue);
    }
}
