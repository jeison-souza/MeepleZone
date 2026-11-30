using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using MeepleZone.Systeme.Noyau;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public class GestionnaireRequeteListerDemandesEnvoyees(IDepotAmitie depotAmitie, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<ListerDemandesEnvoyeesReponse, ListerDemandesEnvoyeesRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<ListerDemandesEnvoyeesReponse> TraiterAsync(ListerDemandesEnvoyeesRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var saut = Pagination.CalculerSaut(requete.Page, requete.TaillePage);
        var page = await _depotAmitie.ListerDemandesEnvoyeesAsync(_utilisateurCourant.Id, saut, requete.TaillePage);

        return new ListerDemandesEnvoyeesReponse([.. page.Items.Select(VersDto)], page.Total);
    }

    // La saisie seule est montrée, et une demande ignorée paraît en attente.
    private static DemandeEnvoyeeDto VersDto(DemandeAmitie demande)
    {
        var statut = demande.Statut == StatutsDemandeAmitie.Rejetee
            ? StatutDemandeEnvoyee.Rejetee
            : StatutDemandeEnvoyee.EnAttente;

        return new DemandeEnvoyeeDto(demande.Id, demande.CodeDestinataire, demande.CourrielDestinataire, statut, demande.CreeLe, NomDestinataire: null, PhotoId: null);
    }
}
