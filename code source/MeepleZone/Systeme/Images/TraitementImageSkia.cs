using MeepleZone.Systeme.Images.Contrats;
using MeepleZone.Systeme.Images.Contrats.Enums;
using MeepleZone.Systeme.Images.Contrats.Modeles;
using MeepleZone.Systeme.Images.Extensions;
using SkiaSharp;
using System;

namespace MeepleZone.Systeme.Images;

/// <summary>
/// Traitement des images avec SkiaSharp (ADR 0020). L'image est toujours décodée puis réencodée : rien du fichier
/// reçu, métadonnées comprises, ne se retrouve dans le résultat.
/// </summary>
public class TraitementImageSkia : ITraitementImage
{
    private const string TypeContenu = "image/webp";

    private const int Qualite = 85;

    public ImagePreparee PreparerCarre(byte[] contenu, int cote, long pixelsMaximum)
    {
        ArgumentNullException.ThrowIfNull(contenu);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cote);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pixelsMaximum);

        if (contenu.Length == 0)
        {
            return Refus(StatutPreparationImage.FormatNonPrisEnCharge);
        }

        using var donnees = SKData.CreateCopy(contenu);
        using var codec = SKCodec.Create(donnees);
        if (codec == null
            || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
        {
            return Refus(StatutPreparationImage.FormatNonPrisEnCharge);
        }

        // Les dimensions viennent de l'en-tête : une image trop grande est refusée avant d'occuper la mémoire.
        var largeur = codec.Info.Width;
        var hauteur = codec.Info.Height;
        if ((long)largeur * hauteur > pixelsMaximum)
        {
            return Refus(StatutPreparationImage.ImageTropGrande);
        }

        // Les couleurs sont ramenées en sRGB. Pour une image animée, le décodage donne la première vue.
        var information = new SKImageInfo(largeur, hauteur, SKColorType.Rgba8888, SKAlphaType.Premul, SKColorSpace.CreateSrgb());
        using var original = new SKBitmap(information);
        if (codec.GetPixels(information, original.GetPixels()) != SKCodecResult.Success)
        {
            return Refus(StatutPreparationImage.ImageIllisible);
        }

        return new ImagePreparee(StatutPreparationImage.Preparee, Encoder(original, codec.EncodedOrigin, cote), TypeContenu);
    }

    private static byte[] Encoder(SKBitmap original, SKEncodedOrigin origine, int cote)
    {
        // Le carré central est le même avant et après le redressement : le recadrage précède la rotation.
        var coteSource = Math.Min(original.Width, original.Height);
        var source = SKRect.Create((original.Width - coteSource) / 2, (original.Height - coteSource) / 2, coteSource, coteSource);

        using var surface = SKSurface.Create(new SKImageInfo(cote, cote, SKColorType.Rgba8888, SKAlphaType.Premul, SKColorSpace.CreateSrgb()));
        var canevas = surface.Canvas;
        canevas.Clear(SKColors.Transparent);
        canevas.SetMatrix(origine.VersRedressement(cote));

        using var image = SKImage.FromBitmap(original);
        var echantillonnage = new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        canevas.DrawImage(image, source, SKRect.Create(0, 0, cote, cote), echantillonnage);

        using var resultat = surface.Snapshot();
        using var encodee = resultat.Encode(SKEncodedImageFormat.Webp, Qualite);

        return encodee.ToArray();
    }

    private static ImagePreparee Refus(StatutPreparationImage statut)
    {
        return new ImagePreparee(statut, null, null);
    }
}
