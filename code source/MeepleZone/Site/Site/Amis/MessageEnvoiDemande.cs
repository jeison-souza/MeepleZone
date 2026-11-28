using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MudBlazor;

namespace MeepleZone.Site.Amis;

/// <summary>
/// Texte affiché après l'envoi d'une demande d'amitié. <paramref name="Reussi"/> indique que la fenêtre d'ajout peut se fermer.
/// </summary>
public sealed record MessageEnvoiDemande(string Texte, Severity Gravite, bool Reussi)
{
    public static MessageEnvoiDemande Pour(StatutEnvoiDemande statut) => statut switch
    {
        StatutEnvoiDemande.Envoyee => new("Demande envoyée.", Severity.Success, true),
        StatutEnvoiDemande.Acceptee => new(
            "Cette personne vous avait déjà envoyé une demande : vous êtes maintenant amis.", Severity.Success, true),
        StatutEnvoiDemande.DejaAmis => new("Vous êtes déjà amis avec cette personne.", Severity.Info, false),
        StatutEnvoiDemande.DemandeASoiMeme => new("Ce code est le vôtre.", Severity.Warning, false),
        StatutEnvoiDemande.CodeIntrouvable => new("Aucun compte ne correspond à ce code.", Severity.Error, false),
        StatutEnvoiDemande.SaisieInvalide => new(
            "Ce code n'est pas valide. Il compte 8 caractères, par exemple AB3K-9XQ2.", Severity.Error, false),
        StatutEnvoiDemande.LimiteAtteinte => new(
            "La limite de demandes envoyées est atteinte. Retirez-en une dans l'onglet « Envoyées ».",
            Severity.Warning,
            false),
        _ => new("La demande n'a pas pu être envoyée. Réessayez.", Severity.Error, false),
    };
}
