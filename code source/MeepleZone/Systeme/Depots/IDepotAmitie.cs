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

    /// <summary>
    /// Marque « annulee » une demande de la personne. La ligne reste en base. Faux si la demande n'est pas la sienne,
    /// n'existe pas ou est déjà annulée.
    /// </summary>
    Task<bool> AnnulerDemandeEnvoyeeAsync(Guid demandeId, Guid demandeurId);

    /// <summary>
    /// Demandes de la personne encore dans sa liste : les demandes annulées ne comptent pas.
    /// </summary>
    Task<int> CompterDemandesEnvoyeesAsync(Guid demandeurId);

    /// <summary>
    /// Demandes par courriel de la personne envoyées depuis le moment donné, quel que soit leur état.
    /// </summary>
    Task<int> CompterDemandesCourrielDepuisAsync(Guid demandeurId, DateTimeOffset depuis);

    /// <summary>
    /// Demandes de la personne envoyées depuis le moment donné, par code ou par courriel, quel que soit leur état.
    /// </summary>
    Task<int> CompterDemandesDepuisAsync(Guid demandeurId, DateTimeOffset depuis);

    /// <summary>
    /// Demandes de toutes les personnes envoyées depuis le moment donné à ce courriel ou au compte donné.
    /// </summary>
    Task<int> CompterDemandesVersDepuisAsync(Guid? destinataireId, string courriel, DateTimeOffset depuis);

    Task<ResultatCreationDemande> CreerDemandeAsync(DemandeAmitie demande);

    /// <summary>
    /// Amis de la personne, triés par nom puis par identifiant.
    /// </summary>
    Task<PageDeResultats<ResultatAmi>> ListerAmisAsync(Guid utilisateurId, int saut, int prendre);

    /// <summary>
    /// Demandes faites par la personne et non annulées, de la plus récente à la plus ancienne.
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

    /// <summary>
    /// Supprime les demandes annulées de la personne qui ont été envoyées avant le moment donné.
    /// </summary>
    Task SupprimerDemandesAnnuleesAsync(Guid demandeurId, DateTimeOffset envoyeesAvant);

    /// <summary>
    /// Demande non annulée de la première personne rattachée à la seconde.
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

    /// <summary>
    /// Vrai si la personne a une demande non annulée faite avec ce courriel.
    /// </summary>
    Task<bool> VerifierDemandeCourrielAsync(Guid demandeurId, string courriel);
}
