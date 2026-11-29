using MeepleZone.Domaines.Compte.Contrats.Enums;
using MudBlazor;

namespace MeepleZone.Site.Affichage;

/// <summary>Texte affiché à la personne pendant la vérification de son courriel (ADR 0017).</summary>
public sealed record MessageVerification(string Titre, string Texte, Severity Gravite);

public static class MessagesVerificationCourriel
{
    private const string CompteIntrouvable = "Votre compte est introuvable. Déconnectez-vous, puis reconnectez-vous.";

    private const string TitreDemande = "Vérification du courriel";

    /// <summary>Réponse à la demande d'un lien, depuis le profil.</summary>
    public static MessageVerification PourDemande(StatutDemandeVerification statut, string? courriel) => statut switch
    {
        StatutDemandeVerification.Envoyee => new(
            TitreDemande,
            $"Un lien de vérification a été envoyé à {courriel}. Ouvrez-le pendant que vous êtes connecté à ce compte.",
            Severity.Success),
        StatutDemandeVerification.AucunCourriel => new(TitreDemande, "Ajoutez d'abord un courriel.", Severity.Warning),
        StatutDemandeVerification.DejaVerifie => new(TitreDemande, "Ce courriel est déjà vérifié.", Severity.Info),
        StatutDemandeVerification.CourrielDejaUtilise => new(
            TitreDemande, "Un autre compte a déjà vérifié ce courriel.", Severity.Error),
        StatutDemandeVerification.TropTot => new(
            TitreDemande, "Une demande vient d'être faite. Attendez un instant avant de recommencer.", Severity.Warning),
        StatutDemandeVerification.LimiteAtteinte => new(
            TitreDemande, "La limite de demandes est atteinte. Réessayez plus tard.", Severity.Warning),
        StatutDemandeVerification.EnvoiImpossible => new(
            TitreDemande, "L'envoi du courriel de vérification n'est pas disponible pour le moment. Réessayez plus tard.", Severity.Warning),
        StatutDemandeVerification.CompteIntrouvable => new(TitreDemande, CompteIntrouvable, Severity.Error),
        _ => new(TitreDemande, "La demande n'a pas pu être faite. Réessayez.", Severity.Error),
    };

    /// <summary>Résultat de l'ouverture du lien.</summary>
    public static MessageVerification PourConfirmation(StatutConfirmationCourriel statut) => statut switch
    {
        StatutConfirmationCourriel.Verifie => new(
            "Courriel vérifié", "Votre courriel est maintenant vérifié.", Severity.Success),
        StatutConfirmationCourriel.LienInvalide => new(
            "Lien non valide",
            "Ce lien ne permet pas de vérifier le courriel de ce compte. Demandez un nouveau lien depuis votre profil.",
            Severity.Error),
        StatutConfirmationCourriel.LienExpire => new(
            "Lien expiré", "Ce lien n'est plus valide. Demandez-en un nouveau depuis votre profil.", Severity.Warning),
        StatutConfirmationCourriel.CourrielDejaUtilise => new(
            "Courriel déjà utilisé", "Un autre compte a déjà vérifié ce courriel.", Severity.Error),
        StatutConfirmationCourriel.CompteIntrouvable => new("Compte introuvable", CompteIntrouvable, Severity.Error),
        _ => new("Vérification impossible", "Le courriel n'a pas pu être vérifié. Réessayez.", Severity.Error),
    };
}
