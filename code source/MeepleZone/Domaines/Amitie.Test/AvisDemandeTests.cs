using AutoFixture;
using FakeItEasy;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Entites;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Amitie.Test;

public class AvisDemandeTests : BaseTest<AvisDemande>
{
    private const string Adresse = "ami@exemple.ca";
    private const string Nom = "Camille";
    private const string LienAmis = "https://exemple.invalid/amis";
    private const string LienProfil = "https://exemple.invalid/profil";

    private static readonly DateTimeOffset Maintenant = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private static readonly DemandeAmitie Demande = new()
    {
        Id = Guid.Parse("019a0000-0000-7000-8000-000000000003"),
        DemandeurId = Guid.Parse("019a0000-0000-7000-8000-000000000001"),
        DestinataireId = Guid.Parse("019a0000-0000-7000-8000-000000000002"),
    };

    private readonly MessageCourriel _avis = new(Adresse, "avis", "texte", "html");

    private readonly MessageCourriel _invitation = new(Adresse, "invitation", "texte", "html");

    private Fake<IDepotAmitie> _depotAmitie = null!;

    private Fake<IRedacteurCourrielAmitie> _redacteur = null!;

    private Fake<ILiensAmitie> _liens = null!;

    private Fake<IEnvoiCourriel> _envoiCourriel = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotAmitie = CreerFausse<IDepotAmitie>();
        _redacteur = CreerFausse<IRedacteurCourrielAmitie>();
        _liens = CreerFausse<ILiensAmitie>();
        _envoiCourriel = CreerFausse<IEnvoiCourriel>();
        Fixture.Inject(new ParametresAmitie());
        FakeTimeProvider.SetUtcNow(Maintenant);
        _liens.CallsTo(x => x.Amis()).Returns(LienAmis);
        _liens.CallsTo(x => x.Profil()).Returns(LienProfil);
        _redacteur.CallsTo(x => x.RedigerAvis(Adresse, Nom, LienAmis)).Returns(_avis);
        _redacteur.CallsTo(x => x.RedigerInvitation(Adresse, Nom, LienProfil)).Returns(_invitation);
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(A<MessageCourriel>._)).Returns(true);
    }

    [Fact]
    public async Task EnvoyerAsync_Avis_EnvoyerLAvisAvecLeLienVersLesAmis()
    {
        // Arrange
        ConfigurerComptes(1, 1);

        // Act
        await InstanceTest.EnvoyerAsync(Demande, new CourrielDemande(Adresse, Nom, invitation: false));

        // Assert
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(_avis)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task EnvoyerAsync_Invitation_EnvoyerLInvitationAvecLeLienVersLeProfil()
    {
        // Arrange
        ConfigurerComptes(1, 1);

        // Act
        await InstanceTest.EnvoyerAsync(Demande, new CourrielDemande(Adresse, Nom, invitation: true));

        // Assert
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(_invitation)).MustHaveHappenedOnceExactly();
    }

    // Les comptes comprennent la demande créée : la cinquième de la personne et la troisième vers l'adresse partent.
    [Fact]
    public async Task EnvoyerAsync_AuxLimites_Envoyer()
    {
        // Arrange
        ConfigurerComptes(5, 3);

        // Act
        await InstanceTest.EnvoyerAsync(Demande, new CourrielDemande(Adresse, Nom, invitation: false));

        // Assert
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(_avis)).MustHaveHappenedOnceExactly();
    }

    [Theory]
    [InlineData(6, 1)]
    [InlineData(1, 4)]
    public async Task EnvoyerAsync_AuDelaDUneLimite_NeRienEnvoyer(int duDemandeur, int versLAdresse)
    {
        // Arrange
        ConfigurerComptes(duDemandeur, versLAdresse);

        // Act
        await InstanceTest.EnvoyerAsync(Demande, new CourrielDemande(Adresse, Nom, invitation: false));

        // Assert
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(A<MessageCourriel>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task EnvoyerAsync_EnvoiEchoue_NeRienLever()
    {
        // Arrange
        ConfigurerComptes(1, 1);
        _envoiCourriel.CallsTo(x => x.EnvoyerAsync(_avis)).Returns(false);

        // Act & Assert
        await InstanceTest.EnvoyerAsync(Demande, new CourrielDemande(Adresse, Nom, invitation: false));
    }

    private void ConfigurerComptes(int duDemandeur, int versLAdresse)
    {
        var depuis = Maintenant.AddHours(-24);
        _depotAmitie.CallsTo(x => x.CompterDemandesDepuisAsync(Demande.DemandeurId, depuis)).Returns(duDemandeur);
        _depotAmitie.CallsTo(x => x.CompterDemandesVersDepuisAsync(Demande.DestinataireId, Adresse, depuis)).Returns(versLAdresse);
    }
}
