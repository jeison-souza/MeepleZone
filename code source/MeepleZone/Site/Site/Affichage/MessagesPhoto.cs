using MeepleZone.Domaines.Compte.Contrats.Enums;

namespace MeepleZone.Site.Affichage;

/// <summary>Messages affichés quand la photo de profil ne peut pas être modifiée ou retirée.</summary>
public static class MessagesPhoto
{
    public const string FichierTropGros = "Cette image dépasse 5 Mo.";

    public const string EnvoiImpossible = "La photo n'a pas pu être enregistrée. Réessayez dans un instant.";

    public const string RetraitImpossible = "La photo n'a pas pu être retirée. Réessayez dans un instant.";

    private const string CompteIntrouvable = "Votre compte est introuvable. Déconnectez-vous, puis reconnectez-vous.";

    private const string Conflit = "La photo a été modifiée ailleurs au même moment. Réessayez.";

    /// <summary>Aucun message quand la photo a été modifiée.</summary>
    public static string? PourModification(StatutModificationPhoto statut) => statut switch
    {
        StatutModificationPhoto.Modifiee => null,
        StatutModificationPhoto.FichierVide => "Ce fichier est vide.",
        StatutModificationPhoto.FichierTropGros => FichierTropGros,
        StatutModificationPhoto.FormatNonPrisEnCharge => "Ce format n'est pas accepté. Choisissez une image JPEG, PNG ou WebP.",
        StatutModificationPhoto.ImageTropGrande => "Les dimensions de cette image dépassent 40 mégapixels.",
        StatutModificationPhoto.ImageIllisible => "Cette image ne peut pas être lue. Essayez avec une autre.",
        StatutModificationPhoto.Conflit => Conflit,
        StatutModificationPhoto.CompteIntrouvable => CompteIntrouvable,
        _ => EnvoiImpossible,
    };

    /// <summary>Aucun message quand il n'y a plus de photo, qu'elle vienne d'être retirée ou l'ait déjà été.</summary>
    public static string? PourRetrait(StatutRetraitPhoto statut) => statut switch
    {
        StatutRetraitPhoto.Retiree or StatutRetraitPhoto.AucunePhoto => null,
        StatutRetraitPhoto.Conflit => Conflit,
        StatutRetraitPhoto.CompteIntrouvable => CompteIntrouvable,
        _ => RetraitImpossible,
    };
}
