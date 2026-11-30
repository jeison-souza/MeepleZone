using MeepleZone.Domaines.Compte.Contrats.Constantes;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Images.Contrats;
using MeepleZone.Systeme.Images.Contrats.Enums;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte.Gestionnaires;

public class GestionnaireRequeteModifierPhoto(
    IDepotPhoto depotPhoto,
    ITraitementImage traitementImage,
    IUtilisateurCourant utilisateurCourant,
    TimeProvider timeProvider)
    : IGestionnaireRequete<ModifierPhotoReponse, ModifierPhotoRequete>
{
    // Image conservée et taille maximale une fois décodée (ADR 0019).
    private const int Cote = 256;

    private const long PixelsMaximum = 40_000_000;

    private const string NomFichier = "photo-profil.webp";

    private readonly IDepotPhoto _depotPhoto = depotPhoto;

    private readonly ITraitementImage _traitementImage = traitementImage;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<ModifierPhotoReponse> TraiterAsync(ModifierPhotoRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        if (requete.Contenu == null || requete.Contenu.Length == 0)
        {
            return Refus(StatutModificationPhoto.FichierVide);
        }

        if (requete.Contenu.Length > LimitesPhoto.TailleMaximaleOctets)
        {
            return Refus(StatutModificationPhoto.FichierTropGros);
        }

        var image = _traitementImage.PreparerCarre(requete.Contenu, Cote, PixelsMaximum);
        if (image.Statut != StatutPreparationImage.Preparee)
        {
            return Refus(image.Statut switch
            {
                StatutPreparationImage.FormatNonPrisEnCharge => StatutModificationPhoto.FormatNonPrisEnCharge,
                StatutPreparationImage.ImageTropGrande => StatutModificationPhoto.ImageTropGrande,
                StatutPreparationImage.ImageIllisible => StatutModificationPhoto.ImageIllisible,
                _ => throw new InvalidOperationException($"Résultat de préparation inattendu : {image.Statut}."),
            });
        }

        var utilisateurId = _utilisateurCourant.Id;
        var photo = new Annexe
        {
            Id = Guid.CreateVersion7(_timeProvider.GetUtcNow()),
            NomFichier = NomFichier,
            Contenu = image.Contenu!,
            TypeMime = image.TypeContenu!,
            TailleOctets = image.Contenu!.Length,
            CreeParId = utilisateurId,
        };

        var resultat = await _depotPhoto.RemplacerPhotoAsync(utilisateurId, photo);

        return resultat switch
        {
            ResultatRemplacementPhoto.Remplacee => new ModifierPhotoReponse(StatutModificationPhoto.Modifiee, photo.Id),
            ResultatRemplacementPhoto.Introuvable => Refus(StatutModificationPhoto.CompteIntrouvable),
            ResultatRemplacementPhoto.Conflit => Refus(StatutModificationPhoto.Conflit),
            _ => throw new InvalidOperationException($"Résultat de remplacement inattendu : {resultat}."),
        };
    }

    private static ModifierPhotoReponse Refus(StatutModificationPhoto statut)
    {
        return new ModifierPhotoReponse(statut, null);
    }
}
