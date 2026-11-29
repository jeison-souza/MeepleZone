using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Depots;

public interface IDepotVerification
{
    /// <summary>
    /// Dans une seule transaction : date la vérification du courriel du compte, retire ce courriel des comptes qui l'ont
    /// sans l'avoir vérifié, puis rattache ou supprime les demandes d'amitié faites à ce courriel, selon la décision de
    /// <paramref name="decider"/>, appelée avec les données lues dans la transaction.
    /// </summary>
    Task<ResultatConfirmationCourriel> ConfirmerCourrielAsync(
        Guid utilisateurId,
        string courriel,
        DateTimeOffset verifieLe,
        Func<ContexteRattachement, DecisionRattachement> decider);

    Task<DemandeVerificationLue?> TrouverDemandeAsync(Guid demandeId);

    /// <summary>
    /// Enregistre la demande. Les demandes créées avant <paramref name="debutFenetre"/> et échues à
    /// <paramref name="maintenant"/> sont supprimées au passage, quel que soit le compte.
    /// </summary>
    Task<ResultatCreationDemandeVerification> CreerDemandeAsync(DemandeVerification demande, DateTimeOffset debutFenetre, DateTimeOffset maintenant);

    Task MarquerEnvoyeeAsync(Guid demandeId, DateTimeOffset envoyeLe);

    /// <summary>
    /// Demandes créées depuis <paramref name="depuis"/> : celles du compte, et celles vers l'adresse, tous comptes confondus.
    /// </summary>
    Task<ActiviteVerification> ObtenirActiviteAsync(Guid utilisateurId, string courriel, DateTimeOffset depuis);
}
