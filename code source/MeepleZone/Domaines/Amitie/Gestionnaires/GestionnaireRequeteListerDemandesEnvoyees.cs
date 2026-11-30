using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Modeles;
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

    // Une demande ignorée paraît en attente. Le nom et la photo ne sont montrés que selon la règle du code (ADR 0019).
    private static DemandeEnvoyeeDto VersDto(ResultatDemandeEnvoyee resultat)
    {
        var demande = resultat.Demande;
        var statut = demande.Statut == StatutsDemandeAmitie.Rejetee
            ? StatutDemandeEnvoyee.Rejetee
            : StatutDemandeEnvoyee.EnAttente;
        var montrer = RegleDemandeParCode.MontreLaPersonne(demande);

        return new DemandeEnvoyeeDto(
            demande.Id,
            demande.CodeDestinataire,
            demande.CourrielDestinataire,
            statut,
            demande.CreeLe,
            montrer ? resultat.NomDestinataire : null,
            montrer ? resultat.PhotoId : null);
    }
}
