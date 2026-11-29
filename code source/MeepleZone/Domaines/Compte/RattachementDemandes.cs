using MeepleZone.Systeme.Depots.Modeles;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MeepleZone.Domaines.Compte;

/// <summary>
/// Sort des demandes d'amitié faites à un courriel au moment de sa vérification (schéma de données).
/// </summary>
public static class RattachementDemandes
{
    public static DecisionRattachement Decider(ContexteRattachement contexte)
    {
        ArgumentNullException.ThrowIfNull(contexte);

        var aRattacher = new List<Guid>();
        var aSupprimer = new List<Guid>();

        foreach (var demande in contexte.Demandes)
        {
            // Inutile quand elle vient de ce compte, d'un ami, ou d'une personne dont une demande est déjà rattachée.
            var inutile = demande.DemandeurId == contexte.UtilisateurId
                || contexte.Amis.Contains(demande.DemandeurId)
                || contexte.DemandeursDejaRattaches.Contains(demande.DemandeurId);

            (inutile ? aSupprimer : aRattacher).Add(demande.Id);
        }

        return new DecisionRattachement(aRattacher, aSupprimer);
    }
}
