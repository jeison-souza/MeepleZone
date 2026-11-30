using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Domaines.Amitie.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;
using Xunit;
using AmitieEntite = MeepleZone.Systeme.Entites.Amitie;

namespace MeepleZone.Domaines.Amitie.Test.Gestionnaires;

public abstract class BaseTestDemandes<T> : BaseTest<T> where T : class
{
    protected static readonly Guid MoiId = Guid.Parse("019a0000-0000-7000-8000-000000000002");

    protected static readonly Guid AutreId = Guid.Parse("019a0000-0000-7000-8000-000000000001");

    protected Fake<IDepotAmitie> DepotAmitie = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        DepotAmitie = CreerFausse<IDepotAmitie>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        _utilisateurCourant.CallsTo(x => x.Id).Returns(MoiId);
    }
}

public class GestionnaireRequeteListerDemandesRecuesTests : BaseTestDemandes<GestionnaireRequeteListerDemandesRecues>
{
    [Fact]
    public async Task TraiterAsync_PageDemandee_RetournerLesDemandesEtLeTotal()
    {
        // Arrange
        var demande = CreerFixture<ResultatDemandeRecue>();
        DepotAmitie.CallsTo(x => x.ListerDemandesRecuesAsync(MoiId, 10, 10))
            .Returns(new PageDeResultats<ResultatDemandeRecue>([demande], 11));

        // Act
        var result = await InstanceTest.TraiterAsync(new ListerDemandesRecuesRequete(2, 10));

        // Assert
        result.Total.Should().Be(11);
        demande.PhotoId.Should().NotBeNull();
        result.Items.Should().Equal(new DemandeRecueDto(demande.Id, demande.NomDemandeur, demande.CreeLe, demande.PhotoId));
    }
}

public class GestionnaireRequeteListerDemandesEnvoyeesTests : BaseTestDemandes<GestionnaireRequeteListerDemandesEnvoyees>
{
    [Theory]
    [InlineData(StatutsDemandeAmitie.EnAttente, StatutDemandeEnvoyee.EnAttente)]
    [InlineData(StatutsDemandeAmitie.Ignoree, StatutDemandeEnvoyee.EnAttente)]
    [InlineData(StatutsDemandeAmitie.Rejetee, StatutDemandeEnvoyee.Rejetee)]
    public async Task TraiterAsync_Demande_MontrerLaSaisieEtCacherQuElleEstIgnoree(string statut, StatutDemandeEnvoyee attendu)
    {
        // Arrange
        var demande = new DemandeAmitie
        {
            Id = Guid.NewGuid(),
            DemandeurId = MoiId,
            DestinataireId = AutreId,
            CourrielDestinataire = "ami@exemple.ca",
            Statut = statut,
        };
        DepotAmitie.CallsTo(x => x.ListerDemandesEnvoyeesAsync(MoiId, 0, 10))
            .Returns(new PageDeResultats<ResultatDemandeEnvoyee>([new ResultatDemandeEnvoyee(demande, "Camille", Guid.NewGuid())], 1));

        // Act
        var result = await InstanceTest.TraiterAsync(new ListerDemandesEnvoyeesRequete(1, 10));

        // Assert : une demande par courriel ne montre jamais le nom ni la photo, même rattachée à un compte.
        result.Total.Should().Be(1);
        result.Items.Should().Equal(new DemandeEnvoyeeDto(demande.Id, null, "ami@exemple.ca", attendu, demande.CreeLe, null, null));
    }

    // Les attentes viennent de l'ADR 0019.
    [Theory]
    [InlineData(StatutsDemandeAmitie.EnAttente, true)]
    [InlineData(StatutsDemandeAmitie.Ignoree, true)]
    [InlineData(StatutsDemandeAmitie.Rejetee, false)]
    public async Task TraiterAsync_DemandeParCode_MontrerLaPersonneTantQueLaDemandeParaitEnAttente(string statut, bool montree)
    {
        // Arrange
        var photoId = Guid.NewGuid();
        var demande = new DemandeAmitie
        {
            Id = Guid.NewGuid(),
            DemandeurId = MoiId,
            DestinataireId = AutreId,
            CodeDestinataire = "ABCDEFGH",
            Statut = statut,
        };
        DepotAmitie.CallsTo(x => x.ListerDemandesEnvoyeesAsync(MoiId, 0, 10))
            .Returns(new PageDeResultats<ResultatDemandeEnvoyee>([new ResultatDemandeEnvoyee(demande, "Camille", photoId)], 1));

        // Act
        var result = await InstanceTest.TraiterAsync(new ListerDemandesEnvoyeesRequete(1, 10));

        // Assert
        var item = result.Items.Should().ContainSingle().Subject;
        item.CodeSaisi.Should().Be("ABCDEFGH");
        item.NomDestinataire.Should().Be(montree ? "Camille" : null);
        item.PhotoId.Should().Be(montree ? photoId : null);
    }
}

public class GestionnaireRequeteAccepterDemandeTests : BaseTestDemandes<GestionnaireRequeteAccepterDemande>
{
    private static readonly Guid DemandeId = Guid.Parse("019a0000-0000-7000-8000-00000000000d");

    [Theory]
    [InlineData(null)]
    [InlineData(StatutsDemandeAmitie.Ignoree)]
    [InlineData(StatutsDemandeAmitie.Rejetee)]
    public async Task TraiterAsync_DemandeAbsenteDeLaBoite_RetournerDemandeIntrouvable(string? statut)
    {
        // Arrange
        var demande = statut == null ? null : new DemandeAmitie { Id = DemandeId, DemandeurId = AutreId, DestinataireId = MoiId, Statut = statut };
        DepotAmitie.CallsTo(x => x.TrouverDemandeRecueAsync(DemandeId, MoiId)).Returns(Task.FromResult(demande));

        // Act
        var result = await InstanceTest.TraiterAsync(new AccepterDemandeRequete(DemandeId));

        // Assert
        result.Statut.Should().Be(StatutTraitementDemande.DemandeIntrouvable);
        DepotAmitie.CallsTo(x => x.AccepterDemandeAsync(A<Guid>._, A<Guid>._, A<AmitieEntite>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(ResultatAcceptationDemande.Acceptee, StatutTraitementDemande.Traitee)]
    [InlineData(ResultatAcceptationDemande.Introuvable, StatutTraitementDemande.DemandeIntrouvable)]
    public async Task TraiterAsync_DemandeEnAttente_CreerLaPaireOrdonnee(ResultatAcceptationDemande resultat, StatutTraitementDemande attendu)
    {
        // Arrange
        var demande = new DemandeAmitie { Id = DemandeId, DemandeurId = AutreId, DestinataireId = MoiId };
        DepotAmitie.CallsTo(x => x.TrouverDemandeRecueAsync(DemandeId, MoiId)).Returns(Task.FromResult<DemandeAmitie?>(demande));
        DepotAmitie.CallsTo(x => x.AccepterDemandeAsync(DemandeId, MoiId, A<AmitieEntite>.That.Matches(a =>
                a.UtilisateurAId == AutreId && a.UtilisateurBId == MoiId)))
            .Returns(resultat);

        // Act
        var result = await InstanceTest.TraiterAsync(new AccepterDemandeRequete(DemandeId));

        // Assert
        result.Statut.Should().Be(attendu);
    }
}

public class GestionnaireRequeteRejeterDemandeTests : BaseTestDemandes<GestionnaireRequeteRejeterDemande>
{
    [Theory]
    [InlineData(ResultatModificationDemande.Modifiee, StatutTraitementDemande.Traitee)]
    [InlineData(ResultatModificationDemande.Introuvable, StatutTraitementDemande.DemandeIntrouvable)]
    public async Task TraiterAsync_EnToutTemps_PasserLaDemandeARejetee(ResultatModificationDemande resultat, StatutTraitementDemande attendu)
    {
        // Arrange
        var demandeId = Guid.NewGuid();
        DepotAmitie.CallsTo(x => x.ModifierStatutDemandeAsync(demandeId, MoiId, "rejetee")).Returns(resultat);

        // Act
        var result = await InstanceTest.TraiterAsync(new RejeterDemandeRequete(demandeId));

        // Assert
        result.Statut.Should().Be(attendu);
    }
}

public class GestionnaireRequeteIgnorerDemandeTests : BaseTestDemandes<GestionnaireRequeteIgnorerDemande>
{
    [Theory]
    [InlineData(ResultatModificationDemande.Modifiee, StatutTraitementDemande.Traitee)]
    [InlineData(ResultatModificationDemande.Introuvable, StatutTraitementDemande.DemandeIntrouvable)]
    public async Task TraiterAsync_EnToutTemps_PasserLaDemandeAIgnoree(ResultatModificationDemande resultat, StatutTraitementDemande attendu)
    {
        // Arrange
        var demandeId = Guid.NewGuid();
        DepotAmitie.CallsTo(x => x.ModifierStatutDemandeAsync(demandeId, MoiId, "ignoree")).Returns(resultat);

        // Act
        var result = await InstanceTest.TraiterAsync(new IgnorerDemandeRequete(demandeId));

        // Assert
        result.Statut.Should().Be(attendu);
    }
}

public class GestionnaireRequeteAnnulerDemandeTests : BaseTestDemandes<GestionnaireRequeteAnnulerDemande>
{
    [Theory]
    [InlineData(true, StatutAnnulationDemande.Annulee)]
    [InlineData(false, StatutAnnulationDemande.DemandeIntrouvable)]
    public async Task TraiterAsync_EnToutTemps_SupprimerSaPropreDemande(bool supprimee, StatutAnnulationDemande attendu)
    {
        // Arrange
        var demandeId = Guid.NewGuid();
        DepotAmitie.CallsTo(x => x.SupprimerDemandeEnvoyeeAsync(demandeId, MoiId)).Returns(supprimee);

        // Act
        var result = await InstanceTest.TraiterAsync(new AnnulerDemandeRequete(demandeId));

        // Assert
        result.Statut.Should().Be(attendu);
    }
}

public class GestionnaireRequeteListerAmisTests : BaseTestDemandes<GestionnaireRequeteListerAmis>
{
    [Theory]
    [InlineData("amis", true)]
    [InlineData("privee", false)]
    public async Task TraiterAsync_Ami_IndiquerSiSaCollectionEstVisible(string visibilite, bool attendu)
    {
        // Arrange
        var depuis = CreerFixture<DateTimeOffset>();
        var photoId = Guid.NewGuid();
        DepotAmitie.CallsTo(x => x.ListerAmisAsync(MoiId, 0, 10))
            .Returns(new PageDeResultats<ResultatAmi>([new ResultatAmi(AutreId, "Camille", depuis, visibilite, photoId)], 1));

        // Act
        var result = await InstanceTest.TraiterAsync(new ListerAmisRequete(1, 10));

        // Assert
        result.Total.Should().Be(1);
        result.Items.Should().Equal(new AmiDto(AutreId, "Camille", depuis, attendu, photoId));
    }
}

public class GestionnaireRequeteRetirerAmiTests : BaseTestDemandes<GestionnaireRequeteRetirerAmi>
{
    [Theory]
    [InlineData(true, StatutRetraitAmi.Retire)]
    [InlineData(false, StatutRetraitAmi.AmiIntrouvable)]
    public async Task TraiterAsync_EnToutTemps_SupprimerLaPaireOrdonnee(bool supprimee, StatutRetraitAmi attendu)
    {
        // Arrange
        DepotAmitie.CallsTo(x => x.SupprimerAmitieAsync(AutreId, MoiId)).Returns(supprimee);

        // Act
        var result = await InstanceTest.TraiterAsync(new RetirerAmiRequete(AutreId));

        // Assert
        result.Statut.Should().Be(attendu);
    }
}
