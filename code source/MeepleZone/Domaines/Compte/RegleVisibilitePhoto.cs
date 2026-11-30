using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites.Constantes;

namespace MeepleZone.Domaines.Compte;

/// <summary>Qui peut voir la photo d'une autre personne (ADR 0019).</summary>
public static class RegleVisibilitePhoto
{
    public static bool PermetDeVoir(LiensPhoto liens)
    {
        if (liens.Amis)
        {
            return true;
        }

        // La demande doit encore figurer dans les demandes reçues de la personne qui regarde.
        if (liens.DemandeDuProprietaire?.Statut == StatutsDemandeAmitie.EnAttente)
        {
            return true;
        }

        // Seulement une demande par code : par courriel, la photo révélerait que l'adresse a un compte.
        return liens.DemandeAuProprietaire is { CodeDestinataire: not null } demande
            && demande.Statut != StatutsDemandeAmitie.Rejetee;
    }
}
