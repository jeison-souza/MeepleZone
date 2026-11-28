using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public class GestionnaireRequeteAnnulerDemande(IDepotAmitie depotAmitie, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<AnnulerDemandeReponse, AnnulerDemandeRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<AnnulerDemandeReponse> TraiterAsync(AnnulerDemandeRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var supprimee = await _depotAmitie.SupprimerDemandeEnvoyeeAsync(requete.DemandeId, _utilisateurCourant.Id);

        return new AnnulerDemandeReponse(supprimee ? StatutAnnulationDemande.Annulee : StatutAnnulationDemande.DemandeIntrouvable);
    }
}
