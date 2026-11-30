using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Noyau;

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

        // Ma propre demande ne montre la personne que dans les cas où la liste des demandes envoyées la montre.
        return liens.DemandeAuProprietaire != null
            && RegleDemandeParCode.MontreLaPersonne(liens.DemandeAuProprietaire);
    }
}
