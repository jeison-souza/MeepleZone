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

public class GestionnaireRequeteEnvoyerDemandeParCourrielTests : BaseTest<GestionnaireRequeteEnvoyerDemandeParCourriel>
{
    private const string CourrielAmi = "ami@exemple.ca";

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
        _demandeur = new Utilisateur { Id = Guid.NewGuid(), Courriel = "moi@exemple.ca", Role = Roles.Membre };
        _utilisateurCourant.CallsTo(x => x.Id).Returns(_demandeur.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ami")]
    [InlineData("ami@exemple")]
    public async Task TraiterAsync_SaisieInvalide_RetournerSaisieInvalideSansConsulterLeDepot(string courriel)
    {
        // Act
        var result = await InstanceTest.TraiterAsync(new EnvoyerDemandeParCourrielRequete(courriel));

        // Assert
        result.Statut.Should().Be(StatutEnvoiDemande.SaisieInvalide);
        _depotAmitie.CallsTo(x => x.TrouverUtilisateurAsync(A<Guid>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_SonPropreCourriel_RetournerDemandeASoiMeme()
    {
        // Arrange
        ConfigurerDemandeur();

        // Act
        var result = await InstanceTest.TraiterAsync(new EnvoyerDemandeParCourrielRequete(" Moi@Exemple.CA "));

        // Assert
        result.Statut.Should().Be(StatutEnvoiDemande.DemandeASoiMeme);
        _envoiDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_CourrielVerifieParUnCompte_TransmettreUneDemandeRattachee()
    {
        // Arrange
        var destinataire = new Utilisateur { Id = Guid.NewGuid(), Role = Roles.Membre };

        // Act
        var transmise = await Envoyer(destinataire);

        // Assert
        transmise.Id.Version.Should().Be(7);
        transmise.DemandeurId.Should().Be(_demandeur.Id);
        transmise.DestinataireId.Should().Be(destinataire.Id);
        transmise.CourrielDestinataire.Should().Be(CourrielAmi);
        transmise.CodeDestinataire.Should().BeNull();
    }

    [Fact]
    public async Task TraiterAsync_CourrielSansCompteVerifie_TransmettreUneDemandeNonRattachee()
    {
        // Act
        var transmise = await Envoyer(null);

        // Assert
        transmise.DestinataireId.Should().BeNull();
        transmise.CourrielDestinataire.Should().Be(CourrielAmi);
    }

    [Fact]
    public async Task TraiterAsync_CourrielDUnCompteTechnique_NeJamaisRattacher()
    {
        // Act
        var transmise = await Envoyer(new Utilisateur { Id = Guid.NewGuid(), Role = Roles.Systeme });

        // Assert
        transmise.DestinataireId.Should().BeNull();
    }

    private async Task<DemandeAmitie> Envoyer(Utilisateur? destinataire)
    {
        ConfigurerDemandeur();
        _depotAmitie.CallsTo(x => x.TrouverUtilisateurParCourrielVerifieAsync(CourrielAmi)).Returns(Task.FromResult(destinataire));
        DemandeAmitie? transmise = null;
        _envoiDemande.CallsTo(x => x.EnvoyerAsync(A<DemandeAmitie>._))
            .Invokes((DemandeAmitie d) => transmise = d)
            .Returns(StatutEnvoiDemande.Envoyee);

        var result = await InstanceTest.TraiterAsync(new EnvoyerDemandeParCourrielRequete("  Ami@Exemple.CA "));

        result.Statut.Should().Be(StatutEnvoiDemande.Envoyee);
        return transmise!;
    }

    private void ConfigurerDemandeur()
    {
        _depotAmitie.CallsTo(x => x.TrouverUtilisateurAsync(_demandeur.Id)).Returns(_demandeur);
    }
}
