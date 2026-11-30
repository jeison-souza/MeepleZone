using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Depots;

public interface IDepotPhoto
{
    /// <summary>
    /// Enregistre l'annexe, en fait la photo du compte et supprime l'ancienne, dans une seule transaction.
    /// </summary>
    Task<ResultatRemplacementPhoto> RemplacerPhotoAsync(Guid utilisateurId, Annexe photo);

    /// <summary>
    /// Retire la photo du compte et supprime son annexe, dans une seule transaction.
    /// </summary>
    Task<ResultatSuppressionPhoto> SupprimerPhotoAsync(Guid utilisateurId);

    /// <summary>
    /// Compte dont cette annexe est la photo, s'il y en a un.
    /// </summary>
    Task<Guid?> TrouverProprietaireAsync(Guid photoId);

    /// <summary>
    /// Ce qui relie la personne qui regarde au compte dont elle veut voir la photo.
    /// </summary>
    Task<LiensPhoto> TrouverLiensAsync(Guid observateurId, Guid proprietaireId);

    /// <summary>
    /// Contenu de l'annexe, seulement si elle est la photo d'un compte.
    /// </summary>
    Task<PhotoLue?> LirePhotoAsync(Guid photoId);
}
