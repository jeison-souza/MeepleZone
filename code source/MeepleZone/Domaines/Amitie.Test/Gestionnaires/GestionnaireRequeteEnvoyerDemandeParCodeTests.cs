using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Domaines.Amitie.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Amitie.Test.Gestionnaires;

public class GestionnaireRequeteEnvoyerDemandeParCodeTests : BaseTest<GestionnaireRequeteEnvoyerDemandeParCode>
{
    private const string CodeDemandeur = "WXYZ2345";

    private const string CodeAmi = "AB3K9XQ2";

    private Fake<IDepotAmitie> _depotAmitie = null!;

    private Fake<IEnvoiDemande> _envoiDemande = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    private Utilisateur _demandeur = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotAmitie = CreerFausse<IDepotAmitie>();
        _envoiDemande = CreerFausse<IEnvoiDemande>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        _demandeur = new Utilisateur { Id = Guid.NewGuid(), CodeAmitie = CodeDemandeur, Role = Roles.Membre };
        _utilisateurCourant.CallsTo(x => x.Id).Returns(_demandeur.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("AB3K9XQ")]
    [InlineData("AB3K9XQ22")]
    [InlineData("AB3K9XQ0")]
    [InlineData("AB3K9XQ1")]
    [InlineData("AB3K9XQO")]
    [InlineData("AB3K9XQI")]
    [InlineData("AB3K 9XQ2")]
    public async Task TraiterAsync_CodeMalForme_RetournerSaisieInvalideSansConsulterLeDepot(string code)
    {
        // Act
        var result = await InstanceTest.TraiterAsync(new EnvoyerDemandeParCodeRequete(code));

        // Assert
        result.Statut.Should().Be(StatutEnvoiDemande.SaisieInvalide);
        _depotAmitie.CallsTo(x => x.TrouverUtilisateurAsync(A<Guid>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData("WXYZ2345")]
    [InlineData("wxyz-2345")]
    public async Task TraiterAsync_SonPropreCode_RetournerDemandeASoiMeme(string code)
    {
        // Arrange
        ConfigurerDemandeur();

        // Act
        var result = await InstanceTest.TraiterAsync(new EnvoyerDemandeParCodeRequete(code));

        // Assert
        result.Statut.Should().Be(StatutEnvoiDemande.DemandeASoiMeme);
        _envoiDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._, A<CourrielDemande?>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_CodeInconnu_RetournerCodeIntrouvable()
    {
        // Arrange
        ConfigurerDemandeur();
        ConfigurerDestinataire(null);

        // Act
        var result = await InstanceTest.TraiterAsync(new EnvoyerDemandeParCodeRequete(CodeAmi));

        // Assert
        result.Statut.Should().Be(StatutEnvoiDemande.CodeIntrouvable);
        _envoiDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._, A<CourrielDemande?>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_CodeDUnCompteTechnique_RetournerCodeIntrouvable()
    {
        // Arrange
        ConfigurerDemandeur();
        ConfigurerDestinataire(new Utilisateur { Id = Guid.NewGuid(), CodeAmitie = CodeAmi, Role = Roles.Systeme });

        // Act
        var result = await InstanceTest.TraiterAsync(new EnvoyerDemandeParCodeRequete(CodeAmi));

        // Assert
        result.Statut.Should().Be(StatutEnvoiDemande.CodeIntrouvable);
        _envoiDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._, A<CourrielDemande?>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData("AB3K9XQ2")]
    [InlineData("  ab3k-9xq2 ")]
    public async Task TraiterAsync_CodeConnu_TransmettreUneDemandeRattacheeAvecLeCodeNormalise(string saisie)
    {
        // Arrange
        var destinataire = new Utilisateur { Id = Guid.NewGuid(), CodeAmitie = CodeAmi, Role = Roles.Membre };
        ConfigurerDemandeur();
        ConfigurerDestinataire(destinataire);
        DemandeAmitie? transmise = null;
        _envoiDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._, A<CourrielDemande?>._))
            .Invokes((DemandeAmitie d, CourrielDemande? _) => transmise = d)
            .Returns(StatutEnvoiDemande.Envoyee);

        // Act
        var result = await InstanceTest.TraiterAsync(new EnvoyerDemandeParCodeRequete(saisie));

        // Assert
        result.Statut.Should().Be(StatutEnvoiDemande.Envoyee);
        transmise.Should().NotBeNull();
        transmise!.Id.Version.Should().Be(7);
        transmise.DemandeurId.Should().Be(_demandeur.Id);
        transmise.DestinataireId.Should().Be(destinataire.Id);
        transmise.CodeDestinataire.Should().Be(CodeAmi);
        transmise.CourrielDestinataire.Should().BeNull();
        transmise.Statut.Should().Be(StatutsDemandeAmitie.EnAttente);
    }

    // Un avis n'est prévu que si le compte visé a un courriel vérifié.
    [Theory]
    [InlineData("ami@exemple.ca", true, true)]
    [InlineData("ami@exemple.ca", false, false)]
    [InlineData(null, false, false)]
    public async Task TraiterAsync_SelonLeCourrielDuCompteVise_PrevoirUnAvis(string? courriel, bool verifie, bool avisAttendu)
    {
        // Arrange
        var destinataire = new Utilisateur
        {
            Id = Guid.NewGuid(),
            CodeAmitie = CodeAmi,
            Role = Roles.Membre,
            Courriel = courriel,
            CourrielVerifieLe = verifie ? DateTimeOffset.UnixEpoch : null,
        };
        ConfigurerDemandeur();
        ConfigurerDestinataire(destinataire);
        CourrielDemande? prevu = null;
        _envoiDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._, A<CourrielDemande?>._))
            .Invokes((DemandeAmitie _, CourrielDemande? c) => prevu = c)
            .Returns(StatutEnvoiDemande.Envoyee);

        // Act
        await InstanceTest.TraiterAsync(new EnvoyerDemandeParCodeRequete(CodeAmi));

        // Assert
        (prevu != null).Should().Be(avisAttendu);
        if (prevu != null)
        {
            prevu.Adresse.Should().Be(courriel);
            prevu.Invitation.Should().BeFalse();
        }
    }

    private void ConfigurerDemandeur()
    {
        _depotAmitie.CallsTo(x => x.TrouverUtilisateurAsync(_demandeur.Id)).Returns(_demandeur);
    }

    private void ConfigurerDestinataire(Utilisateur? destinataire)
    {
        _depotAmitie.CallsTo(x => x.TrouverUtilisateurParCodeAsync(CodeAmi)).Returns(Task.FromResult(destinataire));
    }
}
