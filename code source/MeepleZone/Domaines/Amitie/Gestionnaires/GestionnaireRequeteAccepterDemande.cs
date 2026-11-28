using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public class GestionnaireRequeteAccepterDemande(IDepotAmitie depotAmitie, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<TraiterDemandeReponse, AccepterDemandeRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<TraiterDemandeReponse> TraiterAsync(AccepterDemandeRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var utilisateurId = _utilisateurCourant.Id;
        var demande = await _depotAmitie.TrouverDemandeRecueAsync(requete.DemandeId, utilisateurId);

        // Seule une demande en attente figure dans la boîte de la personne.
        if (demande?.Statut != StatutsDemandeAmitie.EnAttente)
        {
            return new TraiterDemandeReponse(StatutTraitementDemande.DemandeIntrouvable);
        }

        var paire = PaireAmis.Creer(utilisateurId, demande.DemandeurId);
        var resultat = await _depotAmitie.AccepterDemandeAsync(demande.Id, utilisateurId, paire);

        return resultat switch
        {
            ResultatAcceptationDemande.Acceptee => new TraiterDemandeReponse(StatutTraitementDemande.Traitee),
            ResultatAcceptationDemande.Introuvable => new TraiterDemandeReponse(StatutTraitementDemande.DemandeIntrouvable),
            _ => throw new InvalidOperationException($"Résultat d'acceptation inattendu : {resultat}."),
        };
    }
}
