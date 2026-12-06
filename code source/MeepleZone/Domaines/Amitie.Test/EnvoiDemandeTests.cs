using AutoFixture;
using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using System;
using System.Threading.Tasks;
using Xunit;
using AmitieEntite = MeepleZone.Systeme.Entites.Amitie;

namespace MeepleZone.Domaines.Amitie.Test;

public class EnvoiDemandeTests : BaseTest<EnvoiDemande>
{
    private const string Courriel = "ami@exemple.ca";

    private static readonly Guid DemandeurId = Guid.Parse("019a0000-0000-7000-8000-000000000001");

    private static readonly Guid DestinataireId = Guid.Parse("019a0000-0000-7000-8000-000000000002");

    private Fake<IDepotAmitie> _depotAmitie = null!;

    private ParametresAmitie _parametres = null!;

    private Fake<IAvisDemande> _avisDemande = null!;

    private static readonly CourrielDemande Avis = new(Courriel, "Camille", invitation: false);

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotAmitie = CreerFausse<IDepotAmitie>();
        _avisDemande = CreerFausse<IAvisDemande>();
        _avisDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._, A<CourrielDemande>._)).Returns(Task.CompletedTask);
        _depotAmitie.CallsTo(x => x.CompterDemandesCourrielDepuisAsync(DemandeurId, A<DateTimeOffset>._)).Returns(0);
        _parametres = new ParametresAmitie();
        Fixture.Inject(_parametres);
        _depotAmitie.CallsTo(x => x.SupprimerDemandesAnnuleesAsync(A<Guid>._, A<DateTimeOffset>._)).Returns(Task.CompletedTask);
    }

    // Les demandes annulées de plus de 24 heures de la même personne sont effacées à sa demande suivante.
    [Fact]
    public async Task EnvoyerAsync_EnToutTemps_EffacerSesDemandesAnnuleesDePlusDe24Heures()
    {
        // Arrange
        var maintenant = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        FakeTimeProvider.SetUtcNow(maintenant);
        ConfigurerAmitie(true);

        // Act
        await InstanceTest.EnvoyerAsync(CreerDemandeRattachee(), null);

        // Assert
        _depotAmitie.CallsTo(x => x.SupprimerDemandesAnnuleesAsync(DemandeurId, maintenant.AddHours(-24)))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public void ParametresAmitie_ParDefaut_LimiterACinqDemandes()
    {
        new ParametresAmitie().LimiteDemandesEnvoyees.Should().Be(5);
    }

    [Fact]
    public async Task EnvoyerAsync_DejaAmis_RetournerDejaAmisSansCreer()
    {
        // Arrange
        ConfigurerAmitie(true);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.DejaAmis);
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(A<DemandeAmitie>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task EnvoyerAsync_DemandeRecueEnAttente_AccepterAuLieuDeCreer()
    {
        // Arrange
        var recue = new DemandeAmitie { Id = Guid.NewGuid(), DemandeurId = DestinataireId, DestinataireId = DemandeurId };
        ConfigurerAmitie(false);
        ConfigurerDemande(DestinataireId, DemandeurId, recue);
        _depotAmitie.CallsTo(x => x.AccepterDemandeAsync(recue.Id, DemandeurId, A<AmitieEntite>._))
            .Returns(ResultatAcceptationDemande.Acceptee);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.Acceptee);
        _depotAmitie.CallsTo(x => x.AccepterDemandeAsync(recue.Id, DemandeurId, A<AmitieEntite>.That.Matches(a =>
                a.UtilisateurAId == DemandeurId && a.UtilisateurBId == DestinataireId)))
            .MustHaveHappenedOnceExactly();
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(A<DemandeAmitie>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task EnvoyerAsync_DemandeRecueDisparueEntreTemps_CreerLaDemande()
    {
        // Arrange
        var recue = new DemandeAmitie { Id = Guid.NewGuid(), DemandeurId = DestinataireId, DestinataireId = DemandeurId };
        ConfigurerAmitie(false);
        ConfigurerDemande(DestinataireId, DemandeurId, recue);
        ConfigurerDemande(DemandeurId, DestinataireId, null);
        _depotAmitie.CallsTo(x => x.AccepterDemandeAsync(recue.Id, DemandeurId, A<AmitieEntite>._))
            .Returns(ResultatAcceptationDemande.Introuvable);
        ConfigurerNombreEnvoyees(0);
        ConfigurerCreation(ResultatCreationDemande.Creee);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.Envoyee);
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(A<DemandeAmitie>._)).MustHaveHappenedOnceExactly();
    }

    // Une demande ignorée ou rejetée n'est pas acceptée par une demande croisée.
    [Theory]
    [InlineData(StatutsDemandeAmitie.Ignoree)]
    [InlineData(StatutsDemandeAmitie.Rejetee)]
    public async Task EnvoyerAsync_DemandeRecuePlusEnAttente_CreerSansAccepter(string statut)
    {
        // Arrange
        var recue = new DemandeAmitie { Id = Guid.NewGuid(), DemandeurId = DestinataireId, DestinataireId = DemandeurId, Statut = statut };
        ConfigurerAmitie(false);
        ConfigurerDemande(DestinataireId, DemandeurId, recue);
        ConfigurerDemande(DemandeurId, DestinataireId, null);
        ConfigurerNombreEnvoyees(0);
        ConfigurerCreation(ResultatCreationDemande.Creee);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.Envoyee);
        _depotAmitie.CallsTo(x => x.AccepterDemandeAsync(A<Guid>._, A<Guid>._, A<AmitieEntite>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(StatutsDemandeAmitie.EnAttente)]
    [InlineData(StatutsDemandeAmitie.Ignoree)]
    [InlineData(StatutsDemandeAmitie.Rejetee)]
    public async Task EnvoyerAsync_PersonneDejaDemandee_RetournerEnvoyeeSansCreer(string statut)
    {
        // Arrange
        var existante = new DemandeAmitie { DemandeurId = DemandeurId, DestinataireId = DestinataireId, Statut = statut };
        ConfigurerAmitie(false);
        ConfigurerDemande(DestinataireId, DemandeurId, null);
        ConfigurerDemande(DemandeurId, DestinataireId, existante);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.Envoyee);
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(A<DemandeAmitie>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task EnvoyerAsync_CourrielDejaDemande_RetournerEnvoyeeSansCreer()
    {
        // Arrange
        _depotAmitie.CallsTo(x => x.VerifierDemandeCourrielAsync(DemandeurId, Courriel)).Returns(true);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeNonRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.Envoyee);
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(A<DemandeAmitie>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public async Task EnvoyerAsync_LimiteAtteinte_RetournerLimiteAtteinteSansCreer(int nombre)
    {
        // Arrange
        _depotAmitie.CallsTo(x => x.VerifierDemandeCourrielAsync(DemandeurId, Courriel)).Returns(false);
        ConfigurerNombreEnvoyees(nombre);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeNonRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.LimiteAtteinte);
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(A<DemandeAmitie>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(ResultatCreationDemande.Creee)]
    [InlineData(ResultatCreationDemande.DejaExistante)]
    public async Task EnvoyerAsync_SousLaLimite_CreerEtRetournerEnvoyee(ResultatCreationDemande resultat)
    {
        // Arrange
        var demande = CreerDemandeNonRattachee();
        _depotAmitie.CallsTo(x => x.VerifierDemandeCourrielAsync(DemandeurId, Courriel)).Returns(false);
        ConfigurerNombreEnvoyees(4);
        ConfigurerCreation(resultat);

        // Act
        var result = await InstanceTest.EnvoyerAsync(demande, null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.Envoyee);
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(demande)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task EnvoyerAsync_CompteDuCodeSupprimeEntreTemps_RetournerCodeIntrouvable()
    {
        // Arrange
        ConfigurerAmitie(false);
        ConfigurerDemande(DestinataireId, DemandeurId, null);
        ConfigurerDemande(DemandeurId, DestinataireId, null);
        ConfigurerNombreEnvoyees(0);
        ConfigurerCreation(ResultatCreationDemande.DestinataireIntrouvable);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.CodeIntrouvable);
    }

    [Fact]
    public async Task EnvoyerAsync_CompteDuCourrielSupprimeEntreTemps_CreerSansDestinataire()
    {
        // Arrange
        var demande = CreerDemandeNonRattachee();
        demande.DestinataireId = DestinataireId;
        ConfigurerAmitie(false);
        ConfigurerDemande(DestinataireId, DemandeurId, null);
        ConfigurerDemande(DemandeurId, DestinataireId, null);
        _depotAmitie.CallsTo(x => x.VerifierDemandeCourrielAsync(DemandeurId, Courriel)).Returns(false);
        ConfigurerNombreEnvoyees(0);
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(demande))
            .ReturnsNextFromSequence(ResultatCreationDemande.DestinataireIntrouvable, ResultatCreationDemande.Creee);

        // Act
        var result = await InstanceTest.EnvoyerAsync(demande, null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.Envoyee);
        demande.DestinataireId.Should().BeNull();
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(demande)).MustHaveHappenedTwiceExactly();
        // Le compte supprimé ne reçoit pas d'avis.
        _avisDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._, A<CourrielDemande>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(ResultatCreationDemande.Creee, 1)]
    [InlineData(ResultatCreationDemande.DejaExistante, 0)]
    public async Task EnvoyerAsync_AvecUnCourriel_LEnvoyerSeulementSiLaDemandeEstCreee(ResultatCreationDemande resultat, int envois)
    {
        // Arrange
        var demande = CreerDemandeNonRattachee();
        _depotAmitie.CallsTo(x => x.VerifierDemandeCourrielAsync(DemandeurId, Courriel)).Returns(false);
        ConfigurerNombreEnvoyees(0);
        ConfigurerCreation(resultat);

        // Act
        await InstanceTest.EnvoyerAsync(demande, Avis);

        // Assert
        _avisDemande.CallsTo(x => x.EnvoyerAsync(demande, Avis)).MustHaveHappened(envois, Times.Exactly);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public async Task EnvoyerAsync_LimiteQuotidienneDesCourriels_RetournerLimiteCourrielAtteinteSansCreer(int nombre)
    {
        // Arrange
        var maintenant = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        FakeTimeProvider.SetUtcNow(maintenant);
        _depotAmitie.CallsTo(x => x.VerifierDemandeCourrielAsync(DemandeurId, Courriel)).Returns(false);
        _depotAmitie.CallsTo(x => x.CompterDemandesCourrielDepuisAsync(DemandeurId, maintenant.AddHours(-24))).Returns(nombre);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeNonRattachee(), Avis);

        // Assert
        result.Should().Be(StatutEnvoiDemande.LimiteCourrielAtteinte);
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(A<DemandeAmitie>._)).MustNotHaveHappened();
        _avisDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._, A<CourrielDemande>._)).MustNotHaveHappened();
    }

    // La limite quotidienne des demandes par courriel ne bloque pas les demandes par code.
    [Fact]
    public async Task EnvoyerAsync_DemandeParCode_NePasCompterLesDemandesParCourriel()
    {
        // Arrange
        ConfigurerAmitie(false);
        ConfigurerDemande(DestinataireId, DemandeurId, null);
        ConfigurerDemande(DemandeurId, DestinataireId, null);
        ConfigurerNombreEnvoyees(0);
        ConfigurerCreation(ResultatCreationDemande.Creee);

        // Act
        var result = await InstanceTest.EnvoyerAsync(CreerDemandeRattachee(), null);

        // Assert
        result.Should().Be(StatutEnvoiDemande.Envoyee);
        _depotAmitie.CallsTo(x => x.CompterDemandesCourrielDepuisAsync(A<Guid>._, A<DateTimeOffset>._)).MustNotHaveHappened();
    }

    [Fact]
    public void ParametresAmitie_ParDefaut_LimiterLesCourriels()
    {
        var parametres = new ParametresAmitie();

        parametres.LimiteDemandesParJour.Should().Be(5);
        parametres.LimiteCourrielsParAdresse.Should().Be(3);
    }

    private static DemandeAmitie CreerDemandeRattachee()
    {
        return new DemandeAmitie { Id = Guid.NewGuid(), DemandeurId = DemandeurId, DestinataireId = DestinataireId, CodeDestinataire = "AB3K9XQ2" };
    }

    private static DemandeAmitie CreerDemandeNonRattachee()
    {
        return new DemandeAmitie { Id = Guid.NewGuid(), DemandeurId = DemandeurId, CourrielDestinataire = Courriel };
    }

    private void ConfigurerAmitie(bool amis)
    {
        _depotAmitie.CallsTo(x => x.VerifierAmitieAsync(DemandeurId, DestinataireId)).Returns(amis);
    }

    private void ConfigurerDemande(Guid demandeurId, Guid destinataireId, DemandeAmitie? demande)
    {
        _depotAmitie.CallsTo(x => x.TrouverDemandeAsync(demandeurId, destinataireId)).Returns(Task.FromResult(demande));
    }

    private void ConfigurerNombreEnvoyees(int nombre)
    {
        _depotAmitie.CallsTo(x => x.CompterDemandesEnvoyeesAsync(DemandeurId)).Returns(nombre);
    }

    private void ConfigurerCreation(ResultatCreationDemande resultat)
    {
        _depotAmitie.CallsTo(x => x.CreerDemandeAsync(A<DemandeAmitie>._)).Returns(resultat);
    }
}
