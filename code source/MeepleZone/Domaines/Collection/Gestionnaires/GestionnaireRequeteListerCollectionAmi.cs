using MeepleZone.Domaines.Collection.Contrats.Enums;
using MeepleZone.Domaines.Collection.Contrats.Modeles;
using MeepleZone.Domaines.Collection.Extensions;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using MeepleZone.Systeme.Noyau;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Collection.Gestionnaires;

public class GestionnaireRequeteListerCollectionAmi(IDepotCollection depotCollection, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<ListerCollectionAmiReponse, ListerCollectionAmiRequete>
{
    private readonly IDepotCollection _depotCollection = depotCollection;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<ListerCollectionAmiReponse> TraiterAsync(ListerCollectionAmiRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var saut = Pagination.CalculerSaut(requete.Page, requete.TaillePage);

        var recherche = requete.Recherche?.Trim();
        if (string.IsNullOrEmpty(recherche))
        {
            recherche = null;
        }

        var filtre = ValidationFiltre.Convertir(requete.Filtre);

        // L'accès est vérifié à chaque lecture : l'amitié et la visibilité peuvent changer à tout moment.
        var nomAmi = await _depotCollection.TrouverNomAmiPartageantAsync(_utilisateurCourant.Id, requete.AmiId);
        if (nomAmi == null)
        {
            return new ListerCollectionAmiReponse(StatutCollectionAmi.Indisponible, null, [], 0);
        }

        var page = await _depotCollection.ListerPossessionsPartageesAsync(requete.AmiId, recherche, filtre, saut, requete.TaillePage);

        return new ListerCollectionAmiReponse(
            StatutCollectionAmi.Disponible,
            nomAmi,
            [.. page.Items.Select(i => i.Possession.VersDto(i.ModeJeuNom, i.MecaniqueNoms))],
            page.Total);
    }
}
