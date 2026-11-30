using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte.Gestionnaires;

/// <summary>Une photo inexistante et une photo interdite donnent la même réponse : rien.</summary>
public class GestionnaireRequeteObtenirPhoto(IDepotPhoto depotPhoto, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<PhotoDto?, ObtenirPhotoRequete>
{
    private readonly IDepotPhoto _depotPhoto = depotPhoto;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<PhotoDto?> TraiterAsync(ObtenirPhotoRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var proprietaireId = await _depotPhoto.TrouverProprietaireAsync(requete.PhotoId);
        if (proprietaireId == null)
        {
            return null;
        }

        var observateurId = _utilisateurCourant.Id;
        if (proprietaireId != observateurId
            && !RegleVisibilitePhoto.PermetDeVoir(await _depotPhoto.TrouverLiensAsync(observateurId, proprietaireId.Value)))
        {
            return null;
        }

        var photo = await _depotPhoto.LirePhotoAsync(requete.PhotoId);

        return photo == null ? null : new PhotoDto(photo.Contenu, photo.TypeMime);
    }
}
