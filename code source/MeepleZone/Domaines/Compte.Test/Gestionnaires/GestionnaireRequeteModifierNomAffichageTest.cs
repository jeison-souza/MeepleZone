using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Constantes;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Gestionnaires;

public class GestionnaireRequeteModifierNomAffichageTest : BaseTest<GestionnaireRequeteModifierNomAffichage>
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

    [Theory]
    [InlineData("Marie", "Marie")]
    [InlineData("  Marie Tremblay  ", "Marie Tremblay")]
    [InlineData("\tJoão\n", "João")]
    public async Task TraiterAsync_NomValide_EnregistrerLeNomSansEspacesAuxExtremitesPourLUtilisateurCourant(string saisi, string attendu)
    {
        // Arrange
        var utilisateurId = CreerFixture<Guid>();
        _utilisateurCourant.CallsTo(x => x.Id).Returns(utilisateurId);
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(utilisateurId, attendu)).Returns(ResultatModificationNomAffichage.Modifie);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierNomAffichageRequete(saisi));

        // Assert
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(utilisateurId, attendu)).MustHaveHappenedOnceExactly();
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, A<string>._)).MustHaveHappenedOnceExactly();
        result.Statut.Should().Be(StatutModificationNomAffichage.Modifie);
        result.NomAffichage.Should().Be(attendu);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n ")]
    public async Task TraiterAsync_NomVideOuSeulementDesEspaces_RefuserSansRienEnregistrer(string? saisi)
    {
        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierNomAffichageRequete(saisi));

        // Assert
        result.Statut.Should().Be(StatutModificationNomAffichage.NomInvalide);
        result.NomAffichage.Should().BeNull();
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, A<string>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_NomDeLaLongueurMaximale_Accepter()
    {
        // Arrange
        var nom = new string('a', LimitesNomAffichage.LongueurMaximale);
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, nom)).Returns(ResultatModificationNomAffichage.Modifie);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierNomAffichageRequete(nom));

        // Assert
        result.Statut.Should().Be(StatutModificationNomAffichage.Modifie);
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, nom)).MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task TraiterAsync_NomPlusLongQueLeMaximum_RefuserSansRienEnregistrer()
    {
        // Arrange
        var nom = new string('a', LimitesNomAffichage.LongueurMaximale + 1);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierNomAffichageRequete(nom));

        // Assert
        result.Statut.Should().Be(StatutModificationNomAffichage.NomInvalide);
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, A<string>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_EspacesAuxExtremitesAuDelaDuMaximum_CompterSeulementLeNomAppare()
    {
        // Arrange
        var nom = new string('a', LimitesNomAffichage.LongueurMaximale);
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, nom)).Returns(ResultatModificationNomAffichage.Modifie);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierNomAffichageRequete("   " + nom + "   "));

        // Assert
        result.Statut.Should().Be(StatutModificationNomAffichage.Modifie);
    }

    [Fact]
    public async Task TraiterAsync_NomAvecDesElementsDeTexteCombines_CompterChaqueElementUneSeuleFois()
    {
        // Arrange : « é » décomposé (e + accent) et un emoji de deux unités UTF-16 valent chacun un élément de texte.
        var nom = string.Concat(Enumerable.Repeat("é", 25)) + string.Concat(Enumerable.Repeat("\U0001F3B2", 25));
        nom.Length.Should().BeGreaterThan(LimitesNomAffichage.LongueurMaximale);
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, nom)).Returns(ResultatModificationNomAffichage.Modifie);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierNomAffichageRequete(nom));

        // Assert
        result.Statut.Should().Be(StatutModificationNomAffichage.Modifie);
    }

    [Theory]
    [InlineData(ResultatModificationNomAffichage.Modifie, StatutModificationNomAffichage.Modifie)]
    [InlineData(ResultatModificationNomAffichage.Introuvable, StatutModificationNomAffichage.CompteIntrouvable)]
    [InlineData(ResultatModificationNomAffichage.CompteProtege, StatutModificationNomAffichage.CompteProtege)]
    public async Task TraiterAsync_SelonLeResultatDuDepot_RetournerLeStatut(ResultatModificationNomAffichage resultat, StatutModificationNomAffichage attendu)
    {
        // Arrange
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, A<string>._)).Returns(resultat);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierNomAffichageRequete("Marie"));

        // Assert
        result.Statut.Should().Be(attendu);
        result.NomAffichage.Should().Be(attendu == StatutModificationNomAffichage.Modifie ? "Marie" : null);
    }

    [Fact]
    public async Task TraiterAsync_ResultatDuDepotInconnu_LancerUneExceptionOperationInvalide()
    {
        // Arrange
        _depotCompte.CallsTo(x => x.ModifierNomAffichageAsync(A<Guid>._, A<string>._)).Returns((ResultatModificationNomAffichage)99);

        // Act
        var action = () => InstanceTest.TraiterAsync(new ModifierNomAffichageRequete("Marie"));

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
    }
}
