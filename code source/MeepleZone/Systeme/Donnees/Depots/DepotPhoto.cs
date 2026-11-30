using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Donnees.Depots;

public class DepotPhoto(IDbContextFactory<MeepleZoneContexte> fabrique) : IDepotPhoto
{
    private const string CleEtrangereAnnexeCreateur = "fk_annexe_utilisateur_cree_par_id";

    private readonly IDbContextFactory<MeepleZoneContexte> _fabrique = fabrique;

    public async Task<ResultatRemplacementPhoto> RemplacerPhotoAsync(Guid utilisateurId, Annexe photo)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        try
        {
            // Lecture répétable : de deux remplacements simultanés, le second échoue au lieu de laisser une annexe orpheline.
            await using var transaction = await contexte.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);

            // L'entité est chargée puis enregistrée : ExecuteUpdate ne passerait pas par l'intercepteur de modifie_le.
            var utilisateur = await contexte.Utilisateurs.FirstOrDefaultAsync(u => u.Id == utilisateurId);
            if (utilisateur == null)
            {
                return ResultatRemplacementPhoto.Introuvable;
            }

            var anciennePhotoId = utilisateur.PhotoId;
            contexte.Annexes.Add(photo);
            utilisateur.PhotoId = photo.Id;
            await contexte.SaveChangesAsync();

            if (anciennePhotoId != null)
            {
                await contexte.Annexes.Where(a => a.Id == anciennePhotoId).ExecuteDeleteAsync();
            }

            await transaction.CommitAsync();
            return ResultatRemplacementPhoto.Remplacee;
        }
        catch (Exception ex) when (EstUneEcritureConcurrente(ex))
        {
            return ResultatRemplacementPhoto.Conflit;
        }
        catch (Exception ex) when (TrouverErreur(ex) is { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: CleEtrangereAnnexeCreateur })
        {
            // Le compte a été supprimé entre la lecture et l'enregistrement.
            return ResultatRemplacementPhoto.Introuvable;
        }
    }

    public async Task<ResultatSuppressionPhoto> SupprimerPhotoAsync(Guid utilisateurId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        try
        {
            await using var transaction = await contexte.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);

            var utilisateur = await contexte.Utilisateurs.FirstOrDefaultAsync(u => u.Id == utilisateurId);
            if (utilisateur == null)
            {
                return ResultatSuppressionPhoto.Introuvable;
            }

            var photoId = utilisateur.PhotoId;
            if (photoId == null)
            {
                return ResultatSuppressionPhoto.AucunePhoto;
            }

            utilisateur.PhotoId = null;
            await contexte.SaveChangesAsync();
            await contexte.Annexes.Where(a => a.Id == photoId).ExecuteDeleteAsync();

            await transaction.CommitAsync();
            return ResultatSuppressionPhoto.Supprimee;
        }
        catch (Exception ex) when (EstUneEcritureConcurrente(ex))
        {
            return ResultatSuppressionPhoto.Conflit;
        }
    }

    public async Task<Guid?> TrouverProprietaireAsync(Guid photoId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.Utilisateurs
            .AsNoTracking()
            .Where(u => u.PhotoId == photoId)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<LiensPhoto> TrouverLiensAsync(Guid observateurId, Guid proprietaireId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        var amis = await contexte.Amities
            .AsNoTracking()
            .AnyAsync(a => (a.UtilisateurAId == observateurId && a.UtilisateurBId == proprietaireId)
                || (a.UtilisateurAId == proprietaireId && a.UtilisateurBId == observateurId));

        var demandes = await contexte.DemandesAmitie
            .AsNoTracking()
            .Where(d => (d.DemandeurId == proprietaireId && d.DestinataireId == observateurId)
                || (d.DemandeurId == observateurId && d.DestinataireId == proprietaireId))
            .ToListAsync();

        return new LiensPhoto(
            amis,
            demandes.FirstOrDefault(d => d.DemandeurId == proprietaireId),
            demandes.FirstOrDefault(d => d.DemandeurId == observateurId));
    }

    public async Task<PhotoLue?> LirePhotoAsync(Guid photoId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        // La jointure empêche de lire une annexe qui n'est la photo de personne.
        return await contexte.Annexes
            .AsNoTracking()
            .Where(a => a.Id == photoId && contexte.Utilisateurs.Any(u => u.PhotoId == a.Id))
            .Select(a => new PhotoLue(a.Contenu, a.TypeMime))
            .FirstOrDefaultAsync();
    }

    private static bool EstUneEcritureConcurrente(Exception ex)
    {
        return ex is DbUpdateConcurrencyException
            || TrouverErreur(ex) is { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected };
    }

    // EF Core enveloppe les erreurs passagères : l'erreur de PostgreSQL peut être profonde.
    private static PostgresException? TrouverErreur(Exception? ex)
    {
        while (ex != null && ex is not PostgresException)
        {
            ex = ex.InnerException;
        }

        return ex as PostgresException;
    }
}
