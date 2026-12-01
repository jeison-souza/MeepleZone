using AutoFixture;
using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Gestionnaires;

public class GestionnaireRequeteVerifierConnexionTest : BaseTest<GestionnaireRequeteVerifierConnexion>
{
    private Fake<IDepotCompte> _depotCompte = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotCompte = CreerFausse<IDepotCompte>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
    }

    [Fact]
    public async Task TraiterAsync_MemeFournisseurEtMemeCompteExterne_Correspond()
    {
        // Arrange
        var identites = ConfigurerIdentitesDeLUtilisateurCourant();
        var ligne = identites[1];
        var requete = new VerifierConnexionRequete(ligne.Id, ligne.Fournisseur, ligne.IdentifiantCompteExterne);

        // Act
        var result = await InstanceTest.TraiterAsync(requete);

        // Assert
        result.Should().Be(StatutVerificationConnexion.Correspond);
    }

    [Fact]
    public async Task TraiterAsync_CompteExterneDUneAutreLigne_AutreCompte()
    {
        // Arrange
        var identites = ConfigurerIdentitesDeLUtilisateurCourant();
        var requete = new VerifierConnexionRequete(identites[0].Id, identites[0].Fournisseur, identites[1].IdentifiantCompteExterne);

        // Act
        var result = await InstanceTest.TraiterAsync(requete);

        // Assert
        result.Should().Be(StatutVerificationConnexion.AutreCompte);
    }

    [Fact]
    public async Task TraiterAsync_MemeCompteExterneChezUnAutreFournisseur_AutreCompte()
    {
        // Arrange
        var ligne = ConfigurerIdentitesDeLUtilisateurCourant()[0];
        var requete = new VerifierConnexionRequete(ligne.Id, CreerFixture<string>(), ligne.IdentifiantCompteExterne);

        // Act
        var result = await InstanceTest.TraiterAsync(requete);

        // Assert
        result.Should().Be(StatutVerificationConnexion.AutreCompte);
    }

    [Fact]
    public async Task TraiterAsync_IdentifiantExterneQuiNeDiffereQueParLaCasse_AutreCompte()
    {
        // Arrange
        var ligne = ConfigurerIdentitesDeLUtilisateurCourant()[0];
        ligne.IdentifiantCompteExterne = "abc-def";
        var requete = new VerifierConnexionRequete(ligne.Id, ligne.Fournisseur, "ABC-DEF");

        // Act
        var result = await InstanceTest.TraiterAsync(requete);

        // Assert
        result.Should().Be(StatutVerificationConnexion.AutreCompte);
    }

    [Fact]
    public async Task TraiterAsync_LigneQuiNAppartientPasALUtilisateurCourant_ConnexionIntrouvable()
    {
        // Arrange
        var ligne = ConfigurerIdentitesDeLUtilisateurCourant()[0];
        var requete = new VerifierConnexionRequete(CreerFixture<Guid>(), ligne.Fournisseur, ligne.IdentifiantCompteExterne);

        // Act
        var result = await InstanceTest.TraiterAsync(requete);

        // Assert
        result.Should().Be(StatutVerificationConnexion.ConnexionIntrouvable);
    }

    [Fact]
    public async Task TraiterAsync_AucuneIdentite_ConnexionIntrouvable()
    {
        // Arrange
        _utilisateurCourant.CallsTo(x => x.Id).Returns(CreerFixture<Guid>());
        _depotCompte.CallsTo(x => x.ListerIdentitesAsync(A<Guid>._)).Returns(new List<IdentiteExterne>());

        // Act
        var result = await InstanceTest.TraiterAsync(CreerFixture<VerifierConnexionRequete>());

        // Assert
        result.Should().Be(StatutVerificationConnexion.ConnexionIntrouvable);
    }

    // Les fausses sont strictes : tout autre appel au dépôt, dont une écriture, ferait échouer le test.
    private List<IdentiteExterne> ConfigurerIdentitesDeLUtilisateurCourant()
    {
        var utilisateurId = CreerFixture<Guid>();
        List<IdentiteExterne> identites = [.. Fixture.CreateMany<IdentiteExterne>(2)];
        _utilisateurCourant.CallsTo(x => x.Id).Returns(utilisateurId);
        _depotCompte.CallsTo(x => x.ListerIdentitesAsync(utilisateurId)).Returns(identites);
        return identites;
    }
}
