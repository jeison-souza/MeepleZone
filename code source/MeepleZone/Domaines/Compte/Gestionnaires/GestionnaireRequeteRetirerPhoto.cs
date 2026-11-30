using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte.Gestionnaires;

public class GestionnaireRequeteRetirerPhoto(IDepotPhoto depotPhoto, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<RetirerPhotoReponse, RetirerPhotoRequete>
{
    private readonly IDepotPhoto _depotPhoto = depotPhoto;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<RetirerPhotoReponse> TraiterAsync(RetirerPhotoRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var resultat = await _depotPhoto.SupprimerPhotoAsync(_utilisateurCourant.Id);

        return resultat switch
        {
            ResultatSuppressionPhoto.Supprimee => new RetirerPhotoReponse(StatutRetraitPhoto.Retiree),
            ResultatSuppressionPhoto.AucunePhoto => new RetirerPhotoReponse(StatutRetraitPhoto.AucunePhoto),
            ResultatSuppressionPhoto.Introuvable => new RetirerPhotoReponse(StatutRetraitPhoto.CompteIntrouvable),
            ResultatSuppressionPhoto.Conflit => new RetirerPhotoReponse(StatutRetraitPhoto.Conflit),
            _ => throw new InvalidOperationException($"Résultat de suppression inattendu : {resultat}."),
        };
    }
}
