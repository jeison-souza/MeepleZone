using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie;

public class EnvoiDemande(IDepotAmitie depotAmitie, ParametresAmitie parametres, TimeProvider timeProvider) : IEnvoiDemande
{
    private static readonly TimeSpan ConservationDemandesAnnulees = TimeSpan.FromHours(24);

    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly ParametresAmitie _parametres = parametres;

    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<StatutEnvoiDemande> EnvoyerAsync(DemandeAmitie demande)
    {
        ArgumentNullException.ThrowIfNull(demande);

        // Les demandes annulées ne sont conservées que le temps de compter dans la limite quotidienne. Sans tâche
        // planifiée, elles sont effacées à la demande suivante de la même personne.
        await _depotAmitie.SupprimerDemandesAnnuleesAsync(
            demande.DemandeurId,
            _timeProvider.GetUtcNow() - ConservationDemandesAnnulees);

        if (demande.DestinataireId is Guid destinataireId)
        {
            var paire = PaireAmis.Creer(demande.DemandeurId, destinataireId);
            if (await _depotAmitie.VerifierAmitieAsync(paire.UtilisateurAId, paire.UtilisateurBId))
            {
                return StatutEnvoiDemande.DejaAmis;
            }

            // Demandes croisées : la demande déjà reçue est acceptée. Si elle vient de disparaître, l'envoi se poursuit.
            var recue = await _depotAmitie.TrouverDemandeAsync(destinataireId, demande.DemandeurId);
            if (recue?.Statut == StatutsDemandeAmitie.EnAttente
                && await _depotAmitie.AccepterDemandeAsync(recue.Id, demande.DemandeurId, paire) == ResultatAcceptationDemande.Acceptee)
            {
                return StatutEnvoiDemande.Acceptee;
            }

            // Doublon : aucune seconde demande et aucune erreur.
            if (await _depotAmitie.TrouverDemandeAsync(demande.DemandeurId, destinataireId) != null)
            {
                return StatutEnvoiDemande.Envoyee;
            }
        }

        if (demande.CourrielDestinataire != null
            && await _depotAmitie.VerifierDemandeCourrielAsync(demande.DemandeurId, demande.CourrielDestinataire))
        {
            return StatutEnvoiDemande.Envoyee;
        }

        if (await _depotAmitie.CompterDemandesEnvoyeesAsync(demande.DemandeurId) >= _parametres.LimiteDemandesEnvoyees)
        {
            return StatutEnvoiDemande.LimiteAtteinte;
        }

        var resultat = await _depotAmitie.CreerDemandeAsync(demande);

        // Le compte visé a été supprimé entre-temps : une demande par courriel reste valable sans destinataire.
        if (resultat == ResultatCreationDemande.DestinataireIntrouvable && demande.CourrielDestinataire != null)
        {
            demande.DestinataireId = null;
            resultat = await _depotAmitie.CreerDemandeAsync(demande);
        }

        return resultat switch
        {
            ResultatCreationDemande.Creee => StatutEnvoiDemande.Envoyee,
            ResultatCreationDemande.DejaExistante => StatutEnvoiDemande.Envoyee,
            ResultatCreationDemande.DestinataireIntrouvable when demande.CodeDestinataire != null => StatutEnvoiDemande.CodeIntrouvable,
            _ => throw new InvalidOperationException($"Résultat de création inattendu : {resultat}."),
        };
    }
}
