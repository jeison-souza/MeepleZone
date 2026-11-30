using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Depots;

public interface IDepotAmitie
{
    /// <summary>
    /// Crée l'amitié et supprime les demandes entre les deux personnes, dans une seule transaction.
    /// La demande acceptée doit encore être en attente et rattachée au destinataire.
    /// </summary>
    Task<ResultatAcceptationDemande> AccepterDemandeAsync(Guid demandeId, Guid destinataireId, Amitie amitie);

    Task<int> CompterDemandesEnvoyeesAsync(Guid demandeurId);

    Task<ResultatCreationDemande> CreerDemandeAsync(DemandeAmitie demande);

    /// <summary>
    /// Amis de la personne, triés par nom puis par identifiant.
    /// </summary>
    Task<PageDeResultats<ResultatAmi>> ListerAmisAsync(Guid utilisateurId, int saut, int prendre);

    /// <summary>
    /// Demandes faites par la personne, quel que soit leur état, de la plus récente à la plus ancienne.
    /// </summary>
    Task<PageDeResultats<ResultatDemandeEnvoyee>> ListerDemandesEnvoyeesAsync(Guid demandeurId, int saut, int prendre);

    /// <summary>
    /// Demandes en attente rattachées à la personne, de la plus récente à la plus ancienne.
    /// </summary>
    Task<PageDeResultats<ResultatDemandeRecue>> ListerDemandesRecuesAsync(Guid destinataireId, int saut, int prendre);

    /// <summary>
    /// Change l'état d'une demande encore en attente et rattachée au destinataire.
    /// </summary>
    Task<ResultatModificationDemande> ModifierStatutDemandeAsync(Guid demandeId, Guid destinataireId, string statut);

    Task<bool> SupprimerAmitieAsync(Guid utilisateurAId, Guid utilisateurBId);

    Task<bool> SupprimerDemandeEnvoyeeAsync(Guid demandeId, Guid demandeurId);

    /// <summary>
    /// Demande de la première personne rattachée à la seconde, quel que soit son état.
    /// </summary>
    Task<DemandeAmitie?> TrouverDemandeAsync(Guid demandeurId, Guid destinataireId);

    Task<DemandeAmitie?> TrouverDemandeRecueAsync(Guid demandeId, Guid destinataireId);

    Task<Utilisateur?> TrouverUtilisateurAsync(Guid utilisateurId);

    Task<Utilisateur?> TrouverUtilisateurParCodeAsync(string code);

    /// <summary>
    /// Compte qui a vérifié ce courriel, s'il y en a un.
    /// </summary>
    Task<Utilisateur?> TrouverUtilisateurParCourrielVerifieAsync(string courriel);

    Task<bool> VerifierAmitieAsync(Guid utilisateurAId, Guid utilisateurBId);

    Task<bool> VerifierDemandeCourrielAsync(Guid demandeurId, string courriel);
}
