using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using MeepleZone.Systeme.Noyau;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public class GestionnaireRequeteListerAmis(IDepotAmitie depotAmitie, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<ListerAmisReponse, ListerAmisRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<ListerAmisReponse> TraiterAsync(ListerAmisRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var saut = Pagination.CalculerSaut(requete.Page, requete.TaillePage);
        var page = await _depotAmitie.ListerAmisAsync(_utilisateurCourant.Id, saut, requete.TaillePage);

        return new ListerAmisReponse(
            [.. page.Items.Select(a => new AmiDto(a.UtilisateurId, a.NomAffichage, a.AmisDepuis, a.VisibiliteCollection == VisibilitesCollection.Amis, PhotoId: null))],
            page.Total);
    }
}
