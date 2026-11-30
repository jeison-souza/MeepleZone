using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Images.Contrats;
using MeepleZone.Systeme.Images.Contrats.Enums;
using MeepleZone.Systeme.Images.Contrats.Modeles;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Gestionnaires;

// Les limites viennent de l'ADR 0019 et le nom du fichier, du schéma publié.
public class GestionnaireRequeteModifierPhotoTest : BaseTest<GestionnaireRequeteModifierPhoto>
{
    private const int CinqMo = 5 * 1024 * 1024;

    private static readonly Guid MoiId = Guid.Parse("019a0000-0000-7000-8000-00000000000a");

    private static readonly byte[] Fichier = [1, 2, 3];

    private static readonly byte[] ImagePrete = [4, 5, 6, 7];

    private Fake<IDepotPhoto> _depotPhoto = null!;

    private Fake<ITraitementImage> _traitementImage = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotPhoto = CreerFausse<IDepotPhoto>();
        _traitementImage = CreerFausse<ITraitementImage>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        _utilisateurCourant.CallsTo(x => x.Id).Returns(MoiId);
    }

    [Fact]
    public async Task TraiterAsync_ImageValide_EnregistrerLaPhotoPreparee()
    {
        // Arrange
        Annexe? enregistree = null;
        _traitementImage.CallsTo(x => x.PreparerCarre(Fichier, 256, 40_000_000L))
            .Returns(new ImagePreparee(StatutPreparationImage.Preparee, ImagePrete, "image/webp"));
        _depotPhoto.CallsTo(x => x.RemplacerPhotoAsync(MoiId, A<Annexe>._))
            .Invokes((Guid _, Annexe annexe) => enregistree = annexe)
            .Returns(ResultatRemplacementPhoto.Remplacee);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierPhotoRequete(Fichier));

        // Assert
        enregistree.Should().NotBeNull();
        enregistree!.Id.Version.Should().Be(7);
        enregistree.NomFichier.Should().Be("photo-profil.webp");
        enregistree.Contenu.Should().Equal(ImagePrete);
        enregistree.TypeMime.Should().Be("image/webp");
        enregistree.TailleOctets.Should().Be(ImagePrete.Length);
        enregistree.CreeParId.Should().Be(MoiId);
        result.Should().Be(new ModifierPhotoReponse(StatutModificationPhoto.Modifiee, enregistree.Id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task TraiterAsync_FichierAbsent_NeRienTraiter(int? taille)
    {
        // Arrange
        var contenu = taille == null ? null : new byte[taille.Value];

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierPhotoRequete(contenu!));

        // Assert
        result.Should().Be(new ModifierPhotoReponse(StatutModificationPhoto.FichierVide, null));
    }

    [Fact]
    public async Task TraiterAsync_FichierDePlusDeCinqMo_LeRefuser()
    {
        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierPhotoRequete(new byte[CinqMo + 1]));

        // Assert
        result.Should().Be(new ModifierPhotoReponse(StatutModificationPhoto.FichierTropGros, null));
    }

    [Fact]
    public async Task TraiterAsync_FichierDeCinqMo_LAccepter()
    {
        // Arrange
        var contenu = new byte[CinqMo];
        _traitementImage.CallsTo(x => x.PreparerCarre(contenu, 256, 40_000_000L))
            .Returns(new ImagePreparee(StatutPreparationImage.Preparee, ImagePrete, "image/webp"));
        _depotPhoto.CallsTo(x => x.RemplacerPhotoAsync(MoiId, A<Annexe>._)).Returns(ResultatRemplacementPhoto.Remplacee);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierPhotoRequete(contenu));

        // Assert
        result.Statut.Should().Be(StatutModificationPhoto.Modifiee);
    }

    [Theory]
    [InlineData(StatutPreparationImage.FormatNonPrisEnCharge, StatutModificationPhoto.FormatNonPrisEnCharge)]
    [InlineData(StatutPreparationImage.ImageTropGrande, StatutModificationPhoto.ImageTropGrande)]
    [InlineData(StatutPreparationImage.ImageIllisible, StatutModificationPhoto.ImageIllisible)]
    public async Task TraiterAsync_ImageRefusee_NeRienEnregistrer(StatutPreparationImage preparation, StatutModificationPhoto attendu)
    {
        // Arrange
        _traitementImage.CallsTo(x => x.PreparerCarre(Fichier, 256, 40_000_000L))
            .Returns(new ImagePreparee(preparation, null, null));

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierPhotoRequete(Fichier));

        // Assert
        result.Should().Be(new ModifierPhotoReponse(attendu, null));
        _depotPhoto.CallsTo(x => x.RemplacerPhotoAsync(A<Guid>._, A<Annexe>._)).MustNotHaveHappened();
    }

    [Theory]
    [InlineData(ResultatRemplacementPhoto.Introuvable, StatutModificationPhoto.CompteIntrouvable)]
    [InlineData(ResultatRemplacementPhoto.Conflit, StatutModificationPhoto.Conflit)]
    public async Task TraiterAsync_EnregistrementImpossible_LeSignalerSansIdentifiant(
        ResultatRemplacementPhoto resultat, StatutModificationPhoto attendu)
    {
        // Arrange
        _traitementImage.CallsTo(x => x.PreparerCarre(Fichier, 256, 40_000_000L))
            .Returns(new ImagePreparee(StatutPreparationImage.Preparee, ImagePrete, "image/webp"));
        _depotPhoto.CallsTo(x => x.RemplacerPhotoAsync(MoiId, A<Annexe>._)).Returns(resultat);

        // Act
        var result = await InstanceTest.TraiterAsync(new ModifierPhotoRequete(Fichier));

        // Assert
        result.Should().Be(new ModifierPhotoReponse(attendu, null));
    }
}
