using MeepleZone.Systeme.Images.Contrats.Modeles;

namespace MeepleZone.Systeme.Images.Contrats;

public interface ITraitementImage
{
    /// <summary>
    /// Produit une image carrée de <paramref name="cote"/> pixels, orientée correctement, recadrée au centre et sans
    /// métadonnées. Le format est reconnu à partir du contenu, et une image de plus de
    /// <paramref name="pixelsMaximum"/> pixels est refusée avant d'être décodée.
    /// </summary>
    ImagePreparee PreparerCarre(byte[] contenu, int cote, long pixelsMaximum);
}
