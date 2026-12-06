using MeepleZone.Systeme.Courriel.Contrats.Modeles;

namespace MeepleZone.Systeme.Courriel.Contrats;

public interface IRedacteurCourrielAmitie
{
    /// <summary>
    /// Rédige l'avis d'une demande d'amitié, destiné à une personne qui a un compte avec ce courriel vérifié.
    /// </summary>
    MessageCourriel RedigerAvis(string destinataire, string nomDemandeur, string lien);

    /// <summary>
    /// Rédige l'invitation envoyée à un courriel sans compte vérifié. Le texte convient aussi à une personne qui a un
    /// compte sans avoir vérifié ce courriel.
    /// </summary>
    MessageCourriel RedigerInvitation(string destinataire, string nomDemandeur, string lien);
}
