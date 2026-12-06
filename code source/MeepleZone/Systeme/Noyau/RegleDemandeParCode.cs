using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using System;

namespace MeepleZone.Systeme.Noyau;

/// <summary>
/// Ce qu'une demande d'amitié montre de la personne visée à celle qui demande (ADR 0019). La règle sert à la liste des
/// demandes envoyées et à la visibilité de la photo.
/// </summary>
public static class RegleDemandeParCode
{
    /// <summary>
    /// Seulement pour une demande par code d'amitié encore affichée « en attente ». Par courriel, le nom ou la photo
    /// révéleraient que l'adresse a un compte.
    /// </summary>
    public static bool MontreLaPersonne(DemandeAmitie demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        return demande.CodeDestinataire != null
            && demande.Statut is not (StatutsDemandeAmitie.Rejetee or StatutsDemandeAmitie.Annulee);
    }
}
