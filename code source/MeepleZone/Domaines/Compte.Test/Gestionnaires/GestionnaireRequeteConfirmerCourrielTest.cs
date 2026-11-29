using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Gestionnaires;

public class GestionnaireRequeteConfirmerCourrielTest : BaseTest<GestionnaireRequeteConfirmerCourriel>
{
    private const string Courriel = "jean@exemple.ca";

    private static readonly Guid DemandeId = Guid.Parse("019a0000-0000-7000-8000-00000000000d");

    private Fake<IDepotCompte> _depotCompte = null!;

    private Fake<IDepotVerification> _depotVerification = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    private Utilisateur _utilisateur = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotCompte = CreerFausse<IDepotCompte>();
        _depotVerification = CreerFausse<IDepotVerification>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        _utilisateur = new Utilisateur { Id = Guid.NewGuid(), Courriel = Courriel };
        _utilisateurCourant.CallsTo(x => x.Id).Returns(_utilisateur.Id);
    }

    [Fact]
    public async Task TraiterAsync_CompteSupprime_RetournerCompteIntrouvable()
    {
        // Arrange
        _depotCompte.CallsTo(x => x.TrouverUtilisateurAsync(_utilisateur.Id)).Returns(Task.FromResult<Utilisateur?>(null));

        // Act
        var result = await Confirmer();

        // Assert
        result.Should().Be(StatutConfirmationCourriel.CompteIntrouvable);
    }

    [Fact]
    public async Task TraiterAsync_DemandeInconnue_RetournerLienInvalide()
    {
        // Arrange
        ConfigurerUtilisateur();
        ConfigurerDemande(null);

        // Act
        var result = await Confirmer();

        // Assert
        result.Should().Be(StatutConfirmationCourriel.LienInvalide);
        VerifierAucuneConfirmation();
    }

    [Fact]
    public async Task TraiterAsync_DemandeDUnAutreCompte_RetournerLienInvalide()
    {
        // Arrange
        ConfigurerUtilisateur();
        ConfigurerDemande(Demande(utilisateurId: Guid.NewGuid()));

        // Act
        var result = await Confirmer();

        // Assert
        result.Should().Be(StatutConfirmationCourriel.LienInvalide);
        VerifierAucuneConfirmation();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("nouveau@exemple.ca")]
    public async Task TraiterAsync_CourrielDuCompteChange_RetournerLienInvalide(string? courrielActuel)
    {
        // Arrange
        _utilisateur.Courriel = courrielActuel;
        ConfigurerUtilisateur();
        ConfigurerDemande(Demande());

        // Act
        var result = await Confirmer();

        // Assert
        result.Should().Be(StatutConfirmationCourriel.LienInvalide);
        VerifierAucuneConfirmation();
    }

    [Fact]
    public async Task TraiterAsync_CourrielDejaVerifieMemeLienEchu_RetournerVerifieSansRienChanger()
    {
        // Arrange
        _utilisateur.CourrielVerifieLe = FakeTimeProvider.GetUtcNow();
        ConfigurerUtilisateur();
        ConfigurerDemande(Demande(age: TimeSpan.FromDays(3)));

        // Act
        var result = await Confirmer();

        // Assert
        result.Should().Be(StatutConfirmationCourriel.Verifie);
        VerifierAucuneConfirmation();
    }

    [Theory]
    [InlineData(24 * 60)]
    [InlineData(25 * 60)]
    public async Task TraiterAsync_DemandeEchue_RetournerLienExpire(int minutes)
    {
        // Arrange
        ConfigurerUtilisateur();
        ConfigurerDemande(Demande(age: TimeSpan.FromMinutes(minutes)));

        // Act
        var result = await Confirmer();

        // Assert
        result.Should().Be(StatutConfirmationCourriel.LienExpire);
        VerifierAucuneConfirmation();
    }

    [Fact]
    public async Task TraiterAsync_CourrielVerifieParUnAutreCompte_RetournerCourrielDejaUtilise()
    {
        // Arrange
        ConfigurerUtilisateur();
        ConfigurerDemande(Demande());
        _depotCompte.CallsTo(x => x.VerifierPresenceCourrielAsync(Courriel)).Returns(PresenceCourriel.Verifiee);

        // Act
        var result = await Confirmer();

        // Assert
        result.Should().Be(StatutConfirmationCourriel.CourrielDejaUtilise);
        VerifierAucuneConfirmation();
    }

    // Dernière minute de validité; la décision sur les demandes d'amitié est celle du domaine.
    [Theory]
    [InlineData(ResultatConfirmationCourriel.Verifie, StatutConfirmationCourriel.Verifie)]
    [InlineData(ResultatConfirmationCourriel.CourrielDejaUtilise, StatutConfirmationCourriel.CourrielDejaUtilise)]
    [InlineData(ResultatConfirmationCourriel.CourrielModifie, StatutConfirmationCourriel.LienInvalide)]
    [InlineData(ResultatConfirmationCourriel.CompteIntrouvable, StatutConfirmationCourriel.CompteIntrouvable)]
    public async Task TraiterAsync_DemandeValide_ConfirmerAvecLaRegleDeRattachement(
        ResultatConfirmationCourriel resultat, StatutConfirmationCourriel attendu)
    {
        // Arrange
        var maintenant = FakeTimeProvider.GetUtcNow();
        ConfigurerUtilisateur();
        ConfigurerDemande(Demande(age: TimeSpan.FromMinutes((24 * 60) - 1)));
        _depotCompte.CallsTo(x => x.VerifierPresenceCourrielAsync(Courriel)).Returns(PresenceCourriel.NonVerifiee);
        Func<ContexteRattachement, DecisionRattachement>? regle = null;
        _depotVerification
            .CallsTo(x => x.ConfirmerCourrielAsync(_utilisateur.Id, Courriel, maintenant, A<Func<ContexteRattachement, DecisionRattachement>>._))
            .Invokes((Guid _, string _, DateTimeOffset _, Func<ContexteRattachement, DecisionRattachement> f) => regle = f)
            .Returns(resultat);

        // Act
        var result = await Confirmer();

        // Assert
        result.Should().Be(attendu);
        regle.Should().NotBeNull();
        regle!.Method.DeclaringType.Should().Be(typeof(RattachementDemandes));
    }

    private async Task<StatutConfirmationCourriel> Confirmer()
    {
        return (await InstanceTest.TraiterAsync(new ConfirmerCourrielRequete(DemandeId))).Statut;
    }

    private DemandeVerificationLue Demande(Guid? utilisateurId = null, TimeSpan? age = null)
    {
        var creeLe = FakeTimeProvider.GetUtcNow() - (age ?? TimeSpan.FromMinutes(1));

        return new DemandeVerificationLue(DemandeId, utilisateurId ?? _utilisateur.Id, Courriel, creeLe, TimeSpan.FromHours(24));
    }

    private void ConfigurerUtilisateur()
    {
        _depotCompte.CallsTo(x => x.TrouverUtilisateurAsync(_utilisateur.Id)).Returns(_utilisateur);
    }

    private void ConfigurerDemande(DemandeVerificationLue? demande)
    {
        _depotVerification.CallsTo(x => x.TrouverDemandeAsync(DemandeId)).Returns(Task.FromResult(demande));
    }

    private void VerifierAucuneConfirmation()
    {
        _depotVerification
            .CallsTo(x => x.ConfirmerCourrielAsync(A<Guid>._, A<string>._, A<DateTimeOffset>._, A<Func<ContexteRattachement, DecisionRattachement>>._))
            .MustNotHaveHappened();
    }
}
