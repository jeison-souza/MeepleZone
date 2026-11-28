using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public class GestionnaireRequeteRetirerAmi(IDepotAmitie depotAmitie, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<RetirerAmiReponse, RetirerAmiRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<RetirerAmiReponse> TraiterAsync(RetirerAmiRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var paire = PaireAmis.Creer(_utilisateurCourant.Id, requete.AmiId);
        var supprimee = await _depotAmitie.SupprimerAmitieAsync(paire.UtilisateurAId, paire.UtilisateurBId);

        return new RetirerAmiReponse(supprimee ? StatutRetraitAmi.Retire : StatutRetraitAmi.AmiIntrouvable);
    }
}
