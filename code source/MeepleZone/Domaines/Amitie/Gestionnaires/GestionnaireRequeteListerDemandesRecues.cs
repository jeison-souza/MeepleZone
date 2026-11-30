using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using MeepleZone.Systeme.Noyau;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public class GestionnaireRequeteListerDemandesRecues(IDepotAmitie depotAmitie, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<ListerDemandesRecuesReponse, ListerDemandesRecuesRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<ListerDemandesRecuesReponse> TraiterAsync(ListerDemandesRecuesRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var saut = Pagination.CalculerSaut(requete.Page, requete.TaillePage);
        var page = await _depotAmitie.ListerDemandesRecuesAsync(_utilisateurCourant.Id, saut, requete.TaillePage);

        return new ListerDemandesRecuesReponse([.. page.Items.Select(d => new DemandeRecueDto(d.Id, d.NomDemandeur, d.CreeLe, PhotoId: null))], page.Total);
    }
}
