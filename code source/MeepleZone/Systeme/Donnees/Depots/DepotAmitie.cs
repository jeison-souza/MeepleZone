using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Donnees.Depots;

public class DepotAmitie(IDbContextFactory<MeepleZoneContexte> fabrique) : IDepotAmitie
{
    private const string CleEtrangereDestinataire = "fk_demande_amitie_utilisateur_destinataire_id";

    private const string IndexDemandeCourriel = "ix_demande_amitie_demandeur_id_courriel_destinataire";

    private const string IndexDemandeDestinataire = "ix_demande_amitie_demandeur_id_destinataire_id";

    private readonly IDbContextFactory<MeepleZoneContexte> _fabrique = fabrique;

    public async Task<ResultatAcceptationDemande> AccepterDemandeAsync(Guid demandeId, Guid destinataireId, Amitie amitie)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();
        await using var transaction = await contexte.Database.BeginTransactionAsync();

        var supprimees = await contexte.DemandesAmitie
            .Where(d => d.Id == demandeId && d.DestinataireId == destinataireId && d.Statut == StatutsDemandeAmitie.EnAttente)
            .ExecuteDeleteAsync();

        if (supprimees == 0)
        {
            return ResultatAcceptationDemande.Introuvable;
        }

        // Une paire ne peut pas avoir à la fois une amitié et une demande, dans un sens comme dans l'autre.
        // Les demandes annulées restent : elles comptent encore dans la limite quotidienne.
        var a = amitie.UtilisateurAId;
        var b = amitie.UtilisateurBId;
        await contexte.DemandesAmitie
            .Where(d => (d.DemandeurId == a && d.DestinataireId == b) || (d.DemandeurId == b && d.DestinataireId == a))
            .Where(d => d.Statut != StatutsDemandeAmitie.Annulee)
            .ExecuteDeleteAsync();

        if (!await contexte.Amities.AnyAsync(x => x.UtilisateurAId == a && x.UtilisateurBId == b))
        {
            contexte.Amities.Add(amitie);
            await contexte.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return ResultatAcceptationDemande.Acceptee;
    }

    public async Task<bool> AnnulerDemandeEnvoyeeAsync(Guid demandeId, Guid demandeurId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        // L'entité est chargée puis enregistrée : ExecuteUpdate ne passerait pas par l'intercepteur de modifie_le.
        var demande = await contexte.DemandesAmitie
            .FirstOrDefaultAsync(d => d.Id == demandeId && d.DemandeurId == demandeurId && d.Statut != StatutsDemandeAmitie.Annulee);
        if (demande == null)
        {
            return false;
        }

        demande.Statut = StatutsDemandeAmitie.Annulee;

        try
        {
            await contexte.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            // La demande vient d'être acceptée, ou le compte visé supprimé.
            return false;
        }
    }

    public async Task<int> CompterDemandesEnvoyeesAsync(Guid demandeurId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.DemandesAmitie
            .AsNoTracking()
            .CountAsync(d => d.DemandeurId == demandeurId && d.Statut != StatutsDemandeAmitie.Annulee);
    }

    public async Task<int> CompterDemandesCourrielDepuisAsync(Guid demandeurId, DateTimeOffset depuis)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.DemandesAmitie
            .AsNoTracking()
            .CountAsync(d => d.DemandeurId == demandeurId && d.CourrielDestinataire != null && d.CreeLe >= depuis);
    }

    public async Task<int> CompterDemandesDepuisAsync(Guid demandeurId, DateTimeOffset depuis)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.DemandesAmitie
            .AsNoTracking()
            .CountAsync(d => d.DemandeurId == demandeurId && d.CreeLe >= depuis);
    }

    public async Task<int> CompterDemandesVersDepuisAsync(Guid? destinataireId, string courriel, DateTimeOffset depuis)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.DemandesAmitie
            .AsNoTracking()
            .CountAsync(d => d.CreeLe >= depuis
                && (d.CourrielDestinataire == courriel || (destinataireId != null && d.DestinataireId == destinataireId)));
    }

    public async Task<ResultatCreationDemande> CreerDemandeAsync(DemandeAmitie demande)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        try
        {
            contexte.DemandesAmitie.Add(demande);
            await contexte.SaveChangesAsync();
            return ResultatCreationDemande.Creee;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: IndexDemandeCourriel or IndexDemandeDestinataire })
        {
            return ResultatCreationDemande.DejaExistante;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: CleEtrangereDestinataire })
        {
            return ResultatCreationDemande.DestinataireIntrouvable;
        }
    }

    public async Task<PageDeResultats<ResultatAmi>> ListerAmisAsync(Guid utilisateurId, int saut, int prendre)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        var amis =
            from amitie in contexte.Amities.AsNoTracking()
            where amitie.UtilisateurAId == utilisateurId || amitie.UtilisateurBId == utilisateurId
            join ami in contexte.Utilisateurs.AsNoTracking()
                on (amitie.UtilisateurAId == utilisateurId ? amitie.UtilisateurBId : amitie.UtilisateurAId) equals ami.Id
            select new { ami.Id, ami.NomAffichage, amitie.CreeLe, ami.VisibiliteCollection, ami.PhotoId };

        var total = await amis.CountAsync();
        var items = await amis
            .OrderBy(a => a.NomAffichage)
            .ThenBy(a => a.Id)
            .Skip(saut)
            .Take(prendre)
            .ToListAsync();

        return new PageDeResultats<ResultatAmi>(
            [.. items.Select(a => new ResultatAmi(a.Id, a.NomAffichage, a.CreeLe, a.VisibiliteCollection, a.PhotoId))],
            total);
    }

    public async Task<PageDeResultats<ResultatDemandeEnvoyee>> ListerDemandesEnvoyeesAsync(Guid demandeurId, int saut, int prendre)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        // Jointure externe : une demande par courriel peut n'être rattachée à aucun compte.
        var demandes =
            from demande in contexte.DemandesAmitie.AsNoTracking()
            where demande.DemandeurId == demandeurId && demande.Statut != StatutsDemandeAmitie.Annulee
            join utilisateur in contexte.Utilisateurs.AsNoTracking()
                on demande.DestinataireId equals (Guid?)utilisateur.Id into rattaches
            from destinataire in rattaches.DefaultIfEmpty()
            select new
            {
                Demande = demande,
                Nom = destinataire == null ? null : destinataire.NomAffichage,
                PhotoId = destinataire == null ? null : destinataire.PhotoId,
            };

        var total = await demandes.CountAsync();
        var items = await demandes
            .OrderByDescending(d => d.Demande.CreeLe)
            .ThenByDescending(d => d.Demande.Id)
            .Skip(saut)
            .Take(prendre)
            .ToListAsync();

        return new PageDeResultats<ResultatDemandeEnvoyee>(
            [.. items.Select(d => new ResultatDemandeEnvoyee(d.Demande, d.Nom, d.PhotoId))],
            total);
    }

    public async Task<PageDeResultats<ResultatDemandeRecue>> ListerDemandesRecuesAsync(Guid destinataireId, int saut, int prendre)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        var demandes =
            from demande in contexte.DemandesAmitie.AsNoTracking()
            where demande.DestinataireId == destinataireId && demande.Statut == StatutsDemandeAmitie.EnAttente
            join demandeur in contexte.Utilisateurs.AsNoTracking() on demande.DemandeurId equals demandeur.Id
            select new { demande.Id, demandeur.NomAffichage, demande.CreeLe, demandeur.PhotoId };

        var total = await demandes.CountAsync();
        var items = await demandes
            .OrderByDescending(d => d.CreeLe)
            .ThenByDescending(d => d.Id)
            .Skip(saut)
            .Take(prendre)
            .ToListAsync();

        return new PageDeResultats<ResultatDemandeRecue>(
            [.. items.Select(d => new ResultatDemandeRecue(d.Id, d.NomAffichage, d.CreeLe, d.PhotoId))],
            total);
    }

    public async Task<ResultatModificationDemande> ModifierStatutDemandeAsync(Guid demandeId, Guid destinataireId, string statut)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        // L'entité est chargée puis enregistrée : ExecuteUpdate ne passerait pas par l'intercepteur de modifie_le.
        var demande = await contexte.DemandesAmitie
            .FirstOrDefaultAsync(d => d.Id == demandeId && d.DestinataireId == destinataireId && d.Statut == StatutsDemandeAmitie.EnAttente);
        if (demande == null)
        {
            return ResultatModificationDemande.Introuvable;
        }

        demande.Statut = statut;

        try
        {
            await contexte.SaveChangesAsync();
            return ResultatModificationDemande.Modifiee;
        }
        catch (DbUpdateConcurrencyException)
        {
            return ResultatModificationDemande.Introuvable;
        }
    }

    public async Task<bool> SupprimerAmitieAsync(Guid utilisateurAId, Guid utilisateurBId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        var supprimees = await contexte.Amities
            .Where(a => a.UtilisateurAId == utilisateurAId && a.UtilisateurBId == utilisateurBId)
            .ExecuteDeleteAsync();

        return supprimees > 0;
    }

    public async Task SupprimerDemandesAnnuleesAsync(Guid demandeurId, DateTimeOffset envoyeesAvant)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        await contexte.DemandesAmitie
            .Where(d => d.DemandeurId == demandeurId && d.Statut == StatutsDemandeAmitie.Annulee && d.CreeLe < envoyeesAvant)
            .ExecuteDeleteAsync();
    }

    public async Task<DemandeAmitie?> TrouverDemandeAsync(Guid demandeurId, Guid destinataireId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.DemandesAmitie
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.DemandeurId == demandeurId
                && d.DestinataireId == destinataireId
                && d.Statut != StatutsDemandeAmitie.Annulee);
    }

    public async Task<DemandeAmitie?> TrouverDemandeRecueAsync(Guid demandeId, Guid destinataireId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.DemandesAmitie
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == demandeId && d.DestinataireId == destinataireId);
    }

    public async Task<Utilisateur?> TrouverUtilisateurAsync(Guid utilisateurId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.Utilisateurs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == utilisateurId);
    }

    public async Task<Utilisateur?> TrouverUtilisateurParCodeAsync(string code)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.Utilisateurs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.CodeAmitie == code);
    }

    public async Task<Utilisateur?> TrouverUtilisateurParCourrielVerifieAsync(string courriel)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.Utilisateurs
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Courriel == courriel && u.CourrielVerifieLe != null);
    }

    public async Task<bool> VerifierAmitieAsync(Guid utilisateurAId, Guid utilisateurBId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.Amities
            .AsNoTracking()
            .AnyAsync(a => a.UtilisateurAId == utilisateurAId && a.UtilisateurBId == utilisateurBId);
    }

    public async Task<bool> VerifierDemandeCourrielAsync(Guid demandeurId, string courriel)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.DemandesAmitie
            .AsNoTracking()
            .AnyAsync(d => d.DemandeurId == demandeurId
                && d.CourrielDestinataire == courriel
                && d.Statut != StatutsDemandeAmitie.Annulee);
    }
}
