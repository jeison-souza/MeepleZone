using FluentAssertions;
using MeepleZone.Systeme.Images.Contrats.Enums;
using MeepleZone.Systeme.Images.Contrats.Modeles;
using SkiaSharp;
using System;
using System.Text;
using Xunit;

namespace MeepleZone.Systeme.Images.Test;

// Les valeurs attendues viennent de l'ADR 0019 et du schéma publié : WebP de 256 × 256 pixels, sans métadonnées.
public class TraitementImageSkiaTests
{
    private const int Cote = 256;

    private const long PixelsMaximum = 40_000_000;

    private readonly TraitementImageSkia _traitement = new();

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public void PreparerCarre_FormatAccepte_RetourneUnWebPCarre(SKEncodedImageFormat format)
    {
        // Arrange
        var contenu = ImagesDeTest.Quartiers(600, format);

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, PixelsMaximum);

        // Assert
        result.Statut.Should().Be(StatutPreparationImage.Preparee);
        result.TypeContenu.Should().Be("image/webp");

        using var codec = LireCodec(result);
        codec.EncodedFormat.Should().Be(SKEncodedImageFormat.Webp);
        codec.Info.Width.Should().Be(Cote);
        codec.Info.Height.Should().Be(Cote);
    }

    [Fact]
    public void PreparerCarre_ImagePlusPetiteQueLeCarre_LAgrandir()
    {
        // Arrange
        var contenu = ImagesDeTest.Quartiers(40, SKEncodedImageFormat.Png);

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, PixelsMaximum);

        // Assert
        using var image = Decoder(result);
        image.Width.Should().Be(Cote);
        DevraitEtre(image.GetPixel(10, 10), SKColors.Red);
        DevraitEtre(image.GetPixel(Cote - 10, Cote - 10), SKColors.Yellow);
    }

    [Theory]
    [InlineData(900, 300)]
    [InlineData(300, 900)]
    public void PreparerCarre_ImageRectangulaire_RecadrerAuCentre(int largeur, int hauteur)
    {
        // Arrange
        var contenu = ImagesDeTest.Bandes(largeur, hauteur);

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, PixelsMaximum);

        // Assert
        using var image = Decoder(result);
        DevraitEtre(image.GetPixel(5, 5), SKColors.Lime);
        DevraitEtre(image.GetPixel(Cote / 2, Cote / 2), SKColors.Lime);
        DevraitEtre(image.GetPixel(Cote - 6, Cote - 6), SKColors.Lime);
    }

    // Couleurs attendues aux coins, d'après la définition des huit orientations Exif.
    [Theory]
    [InlineData(1, "rouge", "vert", "bleu", "jaune")]
    [InlineData(2, "vert", "rouge", "jaune", "bleu")]
    [InlineData(3, "jaune", "bleu", "vert", "rouge")]
    [InlineData(4, "bleu", "jaune", "rouge", "vert")]
    [InlineData(5, "rouge", "bleu", "vert", "jaune")]
    [InlineData(6, "bleu", "rouge", "jaune", "vert")]
    [InlineData(7, "jaune", "vert", "bleu", "rouge")]
    [InlineData(8, "vert", "jaune", "rouge", "bleu")]
    public void PreparerCarre_PhotoAvecOrientation_LaRedresser(
        int orientation, string hautGauche, string hautDroit, string basGauche, string basDroit)
    {
        // Arrange
        var contenu = ImagesDeTest.AvecExif(ImagesDeTest.Quartiers(600, SKEncodedImageFormat.Jpeg), (ushort)orientation);

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, PixelsMaximum);

        // Assert
        using var image = Decoder(result);
        DevraitEtre(image.GetPixel(40, 40), Couleur(hautGauche));
        DevraitEtre(image.GetPixel(Cote - 40, 40), Couleur(hautDroit));
        DevraitEtre(image.GetPixel(40, Cote - 40), Couleur(basGauche));
        DevraitEtre(image.GetPixel(Cote - 40, Cote - 40), Couleur(basDroit));
    }

    [Fact]
    public void PreparerCarre_PhotoAvecMetadonnees_NEnConserverAucune()
    {
        // Arrange
        var contenu = ImagesDeTest.AvecExif(ImagesDeTest.Quartiers(600, SKEncodedImageFormat.Jpeg), 6);
        Encoding.Latin1.GetString(contenu).Should().Contain(ImagesDeTest.TexteDesMetadonnees);

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, PixelsMaximum);

        // Assert
        var texte = Encoding.Latin1.GetString(result.Contenu!);
        texte.Should().NotContain(ImagesDeTest.TexteDesMetadonnees);
        texte.Should().NotContain("Exif").And.NotContain("EXIF").And.NotContain("XMP");

        using var codec = LireCodec(result);
        codec.EncodedOrigin.Should().Be(SKEncodedOrigin.TopLeft);
    }

    [Fact]
    public void PreparerCarre_ImageTransparente_ConserverLaTransparence()
    {
        // Arrange
        var contenu = ImagesDeTest.Unie(300, 300, SKColors.Transparent, SKEncodedImageFormat.Png);

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, PixelsMaximum);

        // Assert
        using var image = Decoder(result);
        image.GetPixel(Cote / 2, Cote / 2).Alpha.Should().Be(0);
    }

    [Theory]
    [InlineData(9_999, StatutPreparationImage.ImageTropGrande)]
    [InlineData(10_000, StatutPreparationImage.Preparee)]
    public void PreparerCarre_SelonLeNombreDePixels_RefuserAuDelaDuMaximum(long pixelsMaximum, StatutPreparationImage attendu)
    {
        // Arrange
        var contenu = ImagesDeTest.Unie(100, 100, SKColors.Red, SKEncodedImageFormat.Png);

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, pixelsMaximum);

        // Assert
        result.Statut.Should().Be(attendu);
    }

    [Theory]
    // GIF d'un pixel : une image valide, mais d'un format refusé.
    [InlineData("R0lGODlhAQABAIAAAP///wAAACH5BAEAAAAALAAAAAABAAEAAAICRAEAOw==")]
    // Texte quelconque.
    [InlineData("Q2VjaSBuJ2VzdCBwYXMgdW5lIGltYWdlLg==")]
    // Fichier vide.
    [InlineData("")]
    public void PreparerCarre_ContenuDUnAutreFormat_Refuser(string base64)
    {
        // Arrange
        var contenu = Convert.FromBase64String(base64);

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, PixelsMaximum);

        // Assert
        result.Should().Be(new ImagePreparee(StatutPreparationImage.FormatNonPrisEnCharge, null, null));
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    public void PreparerCarre_FichierTronque_LeDeclarerIllisible(SKEncodedImageFormat format)
    {
        // Arrange
        var complet = ImagesDeTest.Quartiers(600, format);
        var contenu = complet.AsSpan(0, complet.Length / 2).ToArray();

        // Act
        var result = _traitement.PreparerCarre(contenu, Cote, PixelsMaximum);

        // Assert
        result.Should().Be(new ImagePreparee(StatutPreparationImage.ImageIllisible, null, null));
    }

    [Fact]
    public void PreparerCarre_ContenuNul_LeverUneException()
    {
        // Act
        var action = () => _traitement.PreparerCarre(null!, Cote, PixelsMaximum);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-1, 100)]
    [InlineData(256, 0)]
    public void PreparerCarre_DimensionsDemandeesInvalides_LeverUneException(int cote, long pixelsMaximum)
    {
        // Act
        var action = () => _traitement.PreparerCarre([1, 2, 3], cote, pixelsMaximum);

        // Assert
        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static SKCodec LireCodec(ImagePreparee image)
    {
        var donnees = SKData.CreateCopy(image.Contenu!);

        return SKCodec.Create(donnees);
    }

    private static SKBitmap Decoder(ImagePreparee image)
    {
        image.Statut.Should().Be(StatutPreparationImage.Preparee);

        return SKBitmap.Decode(image.Contenu);
    }

    private static SKColor Couleur(string nom)
    {
        return nom switch
        {
            "rouge" => SKColors.Red,
            "vert" => SKColors.Lime,
            "bleu" => SKColors.Blue,
            "jaune" => SKColors.Yellow,
            _ => throw new ArgumentOutOfRangeException(nameof(nom), nom, "Couleur inconnue."),
        };
    }

    // La compression avec perte déplace légèrement les couleurs.
    private static void DevraitEtre(SKColor obtenue, SKColor attendue)
    {
        const int Tolerance = 24;

        ((int)obtenue.Red).Should().BeCloseTo(attendue.Red, Tolerance);
        ((int)obtenue.Green).Should().BeCloseTo(attendue.Green, Tolerance);
        ((int)obtenue.Blue).Should().BeCloseTo(attendue.Blue, Tolerance);
    }
}
