using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Gestionnaires;

// La règle de visibilité vient de l'ADR 0019; les valeurs des colonnes, du schéma publié.
public class GestionnaireRequeteObtenirPhotoTest : BaseTest<GestionnaireRequeteObtenirPhoto>
{
    private static readonly Guid MoiId = Guid.Parse("019a0000-0000-7000-8000-00000000000a");

    private static readonly Guid AutreId = Guid.Parse("019a0000-0000-7000-8000-00000000000b");

    private static readonly Guid PhotoId = Guid.Parse("019a0000-0000-7000-8000-00000000000f");

    private static readonly byte[] Contenu = [4, 5, 6];

    private Fake<IDepotPhoto> _depotPhoto = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotPhoto = CreerFausse<IDepotPhoto>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        _utilisateurCourant.CallsTo(x => x.Id).Returns(MoiId);
        _depotPhoto.CallsTo(x => x.LirePhotoAsync(PhotoId)).Returns(new PhotoLue(Contenu, "image/webp"));
    }

    [Fact]
    public async Task TraiterAsync_MaPropreePhoto_LaRetourner()
    {
        // Arrange
        _depotPhoto.CallsTo(x => x.TrouverProprietaireAsync(PhotoId)).Returns(MoiId);

        // Act
        var result = await InstanceTest.TraiterAsync(new ObtenirPhotoRequete(PhotoId));

        // Assert
        result.Should().BeEquivalentTo(new PhotoDto(Contenu, "image/webp"));
    }

    [Fact]
    public async Task TraiterAsync_PhotoDUnAmi_LaRetourner()
    {
        // Arrange
        Preparer(new LiensPhoto(true, null, null));

        // Act
        var result = await InstanceTest.TraiterAsync(new ObtenirPhotoRequete(PhotoId));

        // Assert
        result.Should().BeEquivalentTo(new PhotoDto(Contenu, "image/webp"));
    }

    [Fact]
    public async Task TraiterAsync_AucunLien_NeRienRetourner()
    {
        // Arrange
        Preparer(new LiensPhoto(false, null, null));

        // Act
        var result = await InstanceTest.TraiterAsync(new ObtenirPhotoRequete(PhotoId));

        // Assert
        result.Should().BeNull();
        _depotPhoto.CallsTo(x => x.LirePhotoAsync(A<Guid>._)).MustNotHaveHappened();
    }

    // Seule une demande encore dans mes demandes reçues me montre la photo de la personne qui demande.
    [Theory]
    [InlineData("en_attente", true)]
    [InlineData("ignoree", false)]
    [InlineData("rejetee", false)]
    [InlineData("annulee", false)]
    public async Task TraiterAsync_DemandeRecueDuProprietaire_DependreDeSonStatut(string statut, bool visible)
    {
        // Arrange
        Preparer(new LiensPhoto(false, new DemandeAmitie { Statut = statut, CodeDestinataire = "ABCDEFGH" }, null));

        // Act
        var result = await InstanceTest.TraiterAsync(new ObtenirPhotoRequete(PhotoId));

        // Assert
        (result != null).Should().Be(visible);
    }

    // Par code, la photo reste visible tant que la demande paraît « en attente »; par courriel, jamais.
    [Theory]
    [InlineData("en_attente", "ABCDEFGH", true)]
    [InlineData("ignoree", "ABCDEFGH", true)]
    [InlineData("rejetee", "ABCDEFGH", false)]
    [InlineData("en_attente", null, false)]
    [InlineData("ignoree", null, false)]
    [InlineData("rejetee", null, false)]
    [InlineData("annulee", "ABCDEFGH", false)]
    [InlineData("annulee", null, false)]
    public async Task TraiterAsync_MaDemandeAuProprietaire_DependreDeLaSaisieEtDuStatut(string statut, string? code, bool visible)
    {
        // Arrange
        var demande = new DemandeAmitie
        {
            Statut = statut,
            DestinataireId = AutreId,
            CodeDestinataire = code,
            CourrielDestinataire = code == null ? "ami@exemple.ca" : null,
        };
        Preparer(new LiensPhoto(false, null, demande));

        // Act
        var result = await InstanceTest.TraiterAsync(new ObtenirPhotoRequete(PhotoId));

        // Assert
        (result != null).Should().Be(visible);
    }

    [Fact]
    public async Task TraiterAsync_AnnexeQuiNEstPasUnePhoto_NeRienRetourner()
    {
        // Arrange
        _depotPhoto.CallsTo(x => x.TrouverProprietaireAsync(PhotoId)).Returns((Guid?)null);

        // Act
        var result = await InstanceTest.TraiterAsync(new ObtenirPhotoRequete(PhotoId));

        // Assert
        result.Should().BeNull();
        _depotPhoto.CallsTo(x => x.LirePhotoAsync(A<Guid>._)).MustNotHaveHappened();
    }

    [Fact]
    public async Task TraiterAsync_PhotoRetireeEntreTemps_NeRienRetourner()
    {
        // Arrange
        _depotPhoto.CallsTo(x => x.TrouverProprietaireAsync(PhotoId)).Returns(MoiId);
        _depotPhoto.CallsTo(x => x.LirePhotoAsync(PhotoId)).Returns((PhotoLue?)null);

        // Act
        var result = await InstanceTest.TraiterAsync(new ObtenirPhotoRequete(PhotoId));

        // Assert
        result.Should().BeNull();
    }

    private void Preparer(LiensPhoto liens)
    {
        _depotPhoto.CallsTo(x => x.TrouverProprietaireAsync(PhotoId)).Returns(AutreId);
        _depotPhoto.CallsTo(x => x.TrouverLiensAsync(MoiId, AutreId)).Returns(liens);
    }
}
