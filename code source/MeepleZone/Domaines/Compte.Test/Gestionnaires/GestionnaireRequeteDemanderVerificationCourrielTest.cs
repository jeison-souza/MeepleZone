using AutoFixture;
using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Gestionnaires;

public class GestionnaireRequeteDemanderVerificationCourrielTest : BaseTest<GestionnaireRequeteDemanderVerificationCourriel>
{
    private const string Courriel = "jean@exemple.ca";

    private Fake<IDepotCompte> _depotCompte = null!;

    private Fake<IDepotVerification> _depotVerification = null!;

    private Fake<ILienVerificationCourriel> _lienVerification = null!;

    private Fake<IRedacteurCourrielVerification> _redacteurCourriel = null!;

    private Fake<IEnvoiCourriel> _envoiCourriel = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    private Utilisateur _utilisateur = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotCompte = CreerFausse<IDepotCompte>();
        _depotVerification = CreerFausse<IDepotVerification>();
        _lienVerification = CreerFausse<ILienVerificationCourriel>();
        _redacteurCourriel = CreerFausse<IRedacteurCourrielVerification>();
        _envoiCourriel = CreerFausse<IEnvoiCourriel>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        Fixture.Inject(new ParametresVerificationCourriel());
        _utilisateur = new Utilisateur { Id = Guid.NewGuid(), Courriel = Courriel };
        _utilisateurCourant.CallsTo(x => x.Id).Returns(_utilisateur.Id);
    }

    // Valeurs de l'ADR 0017.
    [Fact]
    public void ParametresVerificationCourriel_ParDefaut_SuivreLAdr()
    {
        // Act
        var parametres = new ParametresVerificationCourriel();

        // Assert
        ParametresVerificationCourriel.Fenetre.Should().Be(TimeSpan.FromHours(24));
        parametres.DureeValidite.Should().Be(TimeSpan.FromHours(24));
        parametres.IntervalleMinimal.Should().Be(TimeSpan.FromMinutes(1));
        parametres.MaximumParCompte.Should().Be(5);
        parametres.MaximumParAdresse.Should().Be(3);
    }

    [Fact]
    public async Task TraiterAsync_CompteSupprime_RetournerCompteIntrouvable()
    {
        // Arrange
        _depotCompte.CallsTo(x => x.TrouverUtilisateurAsync(_utilisateur.Id)).Returns(Task.FromResult<Utilisateur?>(null));

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.CompteIntrouvable);
    }

    [Fact]
    public async Task TraiterAsync_SansCourriel_RetournerAucunCourriel()
    {
        // Arrange
        _utilisateur.Courriel = null;
        ConfigurerUtilisateur();

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.AucunCourriel);
    }

    [Fact]
    public async Task TraiterAsync_CourrielDejaVerifie_RetournerDejaVerifie()
    {
        // Arrange
        _utilisateur.CourrielVerifieLe = FakeTimeProvider.GetUtcNow();
        ConfigurerUtilisateur();

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.DejaVerifie);
    }

    [Fact]
    public async Task TraiterAsync_CourrielVerifieParUnAutreCompte_RetournerCourrielDejaUtiliseSansCreer()
    {
        // Arrange
        ConfigurerUtilisateur();
        ConfigurerPresence(PresenceCourriel.Verifiee);

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.CourrielDejaUtilise);
        VerifierAucuneCreation();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(59)]
    public async Task TraiterAsync_DemandeTropRapprochee_RetournerTropTotSansCreer(int secondes)
    {
        // Arrange
        ConfigurerCourrielAVerifier();
        ConfigurerActivite(new ActiviteVerification(FakeTimeProvider.GetUtcNow().AddSeconds(-secondes), 1, 1));

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.TropTot);
        VerifierAucuneCreation();
    }

    [Theory]
    [InlineData(5, 0)]
    [InlineData(6, 0)]
    [InlineData(0, 3)]
    [InlineData(0, 4)]
    public async Task TraiterAsync_LimiteAtteinte_RetournerLimiteAtteinteSansCreer(int duCompte, int versAdresse)
    {
        // Arrange
        ConfigurerCourrielAVerifier();
        ConfigurerActivite(new ActiviteVerification(null, duCompte, versAdresse));

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.LimiteAtteinte);
        VerifierAucuneCreation();
    }

    // Sur les bornes : une minute écoulée, quatre demandes du compte et deux vers l'adresse.
    [Theory]
    [InlineData(PresenceCourriel.Aucune)]
    [InlineData(PresenceCourriel.NonVerifiee)]
    public async Task TraiterAsync_DemandePermise_EnregistrerEnvoyerEtDater(PresenceCourriel presence)
    {
        // Arrange
        var maintenant = FakeTimeProvider.GetUtcNow();
        ConfigurerUtilisateur();
        ConfigurerPresence(presence);
        ConfigurerActivite(new ActiviteVerification(maintenant.AddMinutes(-1), 4, 2));
        DemandeVerification? creee = null;
        _depotVerification
            .CallsTo(x => x.CreerDemandeAsync(A<DemandeVerification>._, maintenant.AddHours(-24), maintenant))
            .Invokes((DemandeVerification d, DateTimeOffset _, DateTimeOffset _) => creee = d)
            .Returns(ResultatCreationDemandeVerification.Creee);
        var message = new MessageCourriel(Courriel, "Sujet", "Texte", "<p>Texte</p>");
        _lienVerification.CallsTo(x => x.Construire(A<Guid>._)).Returns("https://exemple.invalid/lien");
        _redacteurCourriel
            .CallsTo(x => x.Rediger(Courriel, "https://exemple.invalid/lien", TimeSpan.FromHours(24)))
            .Returns(message);
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(message)).Returns(true);
        _depotVerification.CallsTo(x => x.MarquerEnvoyeeAsync(A<Guid>._, maintenant)).Returns(Task.CompletedTask);

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.Envoyee);
        creee.Should().NotBeNull();
        creee!.Id.Version.Should().Be(7);
        creee.UtilisateurId.Should().Be(_utilisateur.Id);
        creee.Courriel.Should().Be(Courriel);
        creee.DureeValidite.Should().Be(TimeSpan.FromHours(24));
        creee.EnvoyeLe.Should().BeNull();
        _lienVerification.CallsTo(x => x.Construire(creee.Id)).MustHaveHappenedOnceExactly();
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(message)).MustHaveHappenedOnceExactly();
        _depotVerification.CallsTo(x => x.MarquerEnvoyeeAsync(creee.Id, maintenant)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task TraiterAsync_EnvoiEchoue_RetournerEnvoiImpossibleSansDaterLEnvoi()
    {
        // Arrange
        ConfigurerCourrielAVerifier();
        ConfigurerActivite(new ActiviteVerification(null, 0, 0));
        ConfigurerCreation(ResultatCreationDemandeVerification.Creee);
        _lienVerification.CallsTo(x => x.Construire(A<Guid>._)).Returns("https://exemple.invalid/lien");
        _redacteurCourriel
            .CallsTo(x => x.Rediger(A<string>._, A<string>._, A<TimeSpan>._))
            .Returns(new MessageCourriel(Courriel, "Sujet", "Texte", "<p>Texte</p>"));
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(A<MessageCourriel>._)).Returns(false);

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.EnvoiImpossible);
        _depotVerification.CallsTo(x => x.MarquerEnvoyeeAsync(A<Guid>._, A<DateTimeOffset>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_CompteSupprimePendantLEnregistrement_RetournerCompteIntrouvableSansEnvoyer()
    {
        // Arrange
        ConfigurerCourrielAVerifier();
        ConfigurerActivite(new ActiviteVerification(null, 0, 0));
        ConfigurerCreation(ResultatCreationDemandeVerification.CompteIntrouvable);

        // Act
        var result = await Demander();

        // Assert
        result.Should().Be(StatutDemandeVerification.CompteIntrouvable);
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(A<MessageCourriel>._)).MustNotHaveHappened();
    }

    private async Task<StatutDemandeVerification> Demander()
    {
        return (await InstanceTest.TraiterAsync(new DemanderVerificationCourrielRequete())).Statut;
    }

    private void ConfigurerCourrielAVerifier()
    {
        ConfigurerUtilisateur();
        ConfigurerPresence(PresenceCourriel.Aucune);
    }

    private void ConfigurerUtilisateur()
    {
        _depotCompte.CallsTo(x => x.TrouverUtilisateurAsync(_utilisateur.Id)).Returns(_utilisateur);
    }

    private void ConfigurerPresence(PresenceCourriel presence)
    {
        _depotCompte.CallsTo(x => x.VerifierPresenceCourrielAsync(Courriel)).Returns(presence);
    }

    private void ConfigurerActivite(ActiviteVerification activite)
    {
        _depotVerification
            .CallsTo(x => x.ObtenirActiviteAsync(_utilisateur.Id, Courriel, FakeTimeProvider.GetUtcNow().AddHours(-24)))
            .Returns(activite);
    }

    private void ConfigurerCreation(ResultatCreationDemandeVerification resultat)
    {
        _depotVerification
            .CallsTo(x => x.CreerDemandeAsync(A<DemandeVerification>._, A<DateTimeOffset>._, A<DateTimeOffset>._))
            .Returns(resultat);
    }

    private void VerifierAucuneCreation()
    {
        _depotVerification
            .CallsTo(x => x.CreerDemandeAsync(A<DemandeVerification>._, A<DateTimeOffset>._, A<DateTimeOffset>._))
            .MustNotHaveHappened();
    }
}
