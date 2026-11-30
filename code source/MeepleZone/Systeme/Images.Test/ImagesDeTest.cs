using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Text;

namespace MeepleZone.Systeme.Images.Test;

/// <summary>Fabrique les images des tests, sans fichier sur le disque.</summary>
internal static class ImagesDeTest
{
    public const string TexteDesMetadonnees = "POSITION-CONFIDENTIELLE";

    /// <summary>Quatre quartiers : rouge et vert en haut, bleu et jaune en bas.</summary>
    public static byte[] Quartiers(int cote, SKEncodedImageFormat format)
    {
        var moitie = cote / 2f;

        return Dessiner(cote, cote, format, canevas =>
        {
            Remplir(canevas, SKRect.Create(0, 0, moitie, moitie), SKColors.Red);
            Remplir(canevas, SKRect.Create(moitie, 0, moitie, moitie), SKColors.Lime);
            Remplir(canevas, SKRect.Create(0, moitie, moitie, moitie), SKColors.Blue);
            Remplir(canevas, SKRect.Create(moitie, moitie, moitie, moitie), SKColors.Yellow);
        });
    }

    /// <summary>Trois bandes égales : rouge, vert et bleu, de gauche à droite ou de haut en bas.</summary>
    public static byte[] Bandes(int largeur, int hauteur)
    {
        var horizontale = largeur > hauteur;
        var tiers = (horizontale ? largeur : hauteur) / 3f;
        SKColor[] couleurs = [SKColors.Red, SKColors.Lime, SKColors.Blue];

        return Dessiner(largeur, hauteur, SKEncodedImageFormat.Png, canevas =>
        {
            for (var i = 0; i < couleurs.Length; i++)
            {
                var bande = horizontale
                    ? SKRect.Create(i * tiers, 0, tiers, hauteur)
                    : SKRect.Create(0, i * tiers, largeur, tiers);
                Remplir(canevas, bande, couleurs[i]);
            }
        });
    }

    public static byte[] Unie(int largeur, int hauteur, SKColor couleur, SKEncodedImageFormat format)
    {
        return Dessiner(largeur, hauteur, format, canevas => canevas.Clear(couleur));
    }

    /// <summary>
    /// Insère dans un JPEG un segment Exif avec l'orientation demandée et une description reconnaissable, comme le
    /// ferait un appareil photo.
    /// </summary>
    public static byte[] AvecExif(byte[] jpeg, ushort orientation)
    {
        var description = Encoding.ASCII.GetBytes(TexteDesMetadonnees + "\0");

        // En-tête TIFF petit-boutiste, puis un répertoire de deux entrées : description (0x010E) et orientation (0x0112).
        const int DebutDuTexte = 8 + 2 + (2 * 12) + 4;
        var tiff = new List<byte> { 0x49, 0x49, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00, 0x02, 0x00 };
        tiff.AddRange([0x0E, 0x01, 0x02, 0x00]);
        tiff.AddRange(BitConverter.GetBytes(description.Length));
        tiff.AddRange(BitConverter.GetBytes(DebutDuTexte));
        tiff.AddRange([0x12, 0x01, 0x03, 0x00, 0x01, 0x00, 0x00, 0x00]);
        tiff.AddRange(BitConverter.GetBytes(orientation));
        tiff.AddRange([0x00, 0x00]);
        tiff.AddRange([0x00, 0x00, 0x00, 0x00]);
        tiff.AddRange(description);

        var charge = new List<byte>(Encoding.ASCII.GetBytes("Exif\0\0"));
        charge.AddRange(tiff);
        var longueur = charge.Count + 2;

        // Le segment APP1 se place juste après le marqueur de début d'image.
        var resultat = new List<byte> { jpeg[0], jpeg[1], 0xFF, 0xE1, (byte)(longueur >> 8), (byte)(longueur & 0xFF) };
        resultat.AddRange(charge);
        resultat.AddRange(jpeg.AsSpan(2).ToArray());

        return [.. resultat];
    }

    private static byte[] Dessiner(int largeur, int hauteur, SKEncodedImageFormat format, Action<SKCanvas> dessin)
    {
        using var surface = SKSurface.Create(new SKImageInfo(largeur, hauteur));
        surface.Canvas.Clear(SKColors.Transparent);
        dessin(surface.Canvas);

        using var image = surface.Snapshot();
        using var donnees = image.Encode(format, 100);

        return donnees.ToArray();
    }

    private static void Remplir(SKCanvas canevas, SKRect zone, SKColor couleur)
    {
        using var pinceau = new SKPaint { Color = couleur };
        canevas.DrawRect(zone, pinceau);
    }
}
