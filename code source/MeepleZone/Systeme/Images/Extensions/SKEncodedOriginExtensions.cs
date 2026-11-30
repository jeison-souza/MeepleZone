using SkiaSharp;

namespace MeepleZone.Systeme.Images.Extensions;

public static class SKEncodedOriginExtensions
{
    /// <summary>
    /// Transformation qui redresse un carré de <paramref name="cote"/> pixels dessiné tel qu'il est enregistré,
    /// selon son orientation Exif.
    /// </summary>
    public static SKMatrix VersRedressement(this SKEncodedOrigin origine, int cote)
    {
        // Les valeurs d'une ligne donnent x' = a·x + b·y + c; celles de la suivante, y' = d·x + e·y + f.
        return origine switch
        {
            SKEncodedOrigin.TopRight => Matrice(-1, 0, cote, 0, 1, 0),
            SKEncodedOrigin.BottomRight => Matrice(-1, 0, cote, 0, -1, cote),
            SKEncodedOrigin.BottomLeft => Matrice(1, 0, 0, 0, -1, cote),
            SKEncodedOrigin.LeftTop => Matrice(0, 1, 0, 1, 0, 0),
            SKEncodedOrigin.RightTop => Matrice(0, -1, cote, 1, 0, 0),
            SKEncodedOrigin.RightBottom => Matrice(0, -1, cote, -1, 0, cote),
            SKEncodedOrigin.LeftBottom => Matrice(0, 1, 0, -1, 0, cote),
            _ => SKMatrix.Identity,
        };
    }

    private static SKMatrix Matrice(float a, float b, float c, float d, float e, float f)
    {
        return new SKMatrix(a, b, c, d, e, f, 0, 0, 1);
    }
}
