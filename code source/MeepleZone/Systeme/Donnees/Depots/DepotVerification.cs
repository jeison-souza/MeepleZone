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

public class DepotVerification(IDbContextFactory<MeepleZoneContexte> fabrique) : IDepotVerification
{
    private const string CleEtrangereUtilisateur = "fk_demande_verification_utilisateur_utilisateur_id";

    private const string IndexUtilisateurCourriel = "ix_utilisateur_courriel";

    private readonly IDbContextFactory<MeepleZoneContexte> _fabrique = fabrique;

    public async Task<ResultatConfirmationCourriel> ConfirmerCourrielAsync(
        Guid utilisateurId,
        string courriel,
        DateTimeOffset verifieLe,
        Func<ContexteRattachement, DecisionRattachement> decider)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();
        await using var transaction = await contexte.Database.BeginTransactionAsync();

        // Les entités sont chargées puis enregistrées : l'intercepteur met à jour modifie_le.
        var utilisateur = await contexte.Utilisateurs.FirstOrDefaultAsync(u => u.Id == utilisateurId);
        if (utilisateur == null)
        {
            return ResultatConfirmationCourriel.CompteIntrouvable;
        }

        if (!string.Equals(utilisateur.Courriel, courriel, StringComparison.OrdinalIgnoreCase))
        {
            return ResultatConfirmationCourriel.CourrielModifie;
        }

        utilisateur.CourrielVerifieLe = verifieLe;

        // Le premier compte qui vérifie le courriel l'obtient (ADR 0017).
        var autres = await contexte.Utilisateurs
            .Where(u => u.Id != utilisateurId && u.Courriel == courriel && u.CourrielVerifieLe == null)
            .ToListAsync();
        foreach (var autre in autres)
        {
            autre.Courriel = null;
        }

        var demandes = await contexte.DemandesAmitie
            .Where(d => d.CourrielDestinataire == courriel
                && d.DestinataireId == null
                && d.Statut != StatutsDemandeAmitie.Annulee)
            .ToListAsync();

        if (demandes.Count > 0)
        {
            var dejaRattaches = await contexte.DemandesAmitie
                .AsNoTracking()
                .Where(d => d.DestinataireId == utilisateurId && d.Statut != StatutsDemandeAmitie.Annulee)
                .Select(d => d.DemandeurId)
                .ToListAsync();

            var amis = await contexte.Amities
                .AsNoTracking()
                .Where(a => a.UtilisateurAId == utilisateurId || a.UtilisateurBId == utilisateurId)
                .Select(a => a.UtilisateurAId == utilisateurId ? a.UtilisateurBId : a.UtilisateurAId)
                .ToListAsync();

            var decision = decider(new ContexteRattachement(
                utilisateurId,
                [.. demandes.Select(d => new DemandeNonRattachee(d.Id, d.DemandeurId))],
                dejaRattaches,
                amis));

            foreach (var demande in demandes.Where(d => decision.ARattacher.Contains(d.Id)))
            {
                demande.DestinataireId = utilisateurId;
            }

            contexte.DemandesAmitie.RemoveRange(demandes.Where(d => decision.ASupprimer.Contains(d.Id)));
        }

        try
        {
            await contexte.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: IndexUtilisateurCourriel })
        {
            return ResultatConfirmationCourriel.CourrielDejaUtilise;
        }

        await transaction.CommitAsync();
        return ResultatConfirmationCourriel.Verifie;
    }

    public async Task<DemandeVerificationLue?> TrouverDemandeAsync(Guid demandeId)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        return await contexte.DemandesVerification
            .AsNoTracking()
            .Where(d => d.Id == demandeId)
            .Select(d => new DemandeVerificationLue(d.Id, d.UtilisateurId, d.Courriel, d.CreeLe, d.DureeValidite))
            .FirstOrDefaultAsync();
    }

    public async Task<ResultatCreationDemandeVerification> CreerDemandeAsync(DemandeVerification demande, DateTimeOffset debutFenetre, DateTimeOffset maintenant)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        await contexte.DemandesVerification
            .Where(d => d.CreeLe < debutFenetre && d.CreeLe + d.DureeValidite < maintenant)
            .ExecuteDeleteAsync();

        try
        {
            contexte.DemandesVerification.Add(demande);
            await contexte.SaveChangesAsync();
            return ResultatCreationDemandeVerification.Creee;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: CleEtrangereUtilisateur })
        {
            return ResultatCreationDemandeVerification.CompteIntrouvable;
        }
    }

    public async Task MarquerEnvoyeeAsync(Guid demandeId, DateTimeOffset envoyeLe)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        // La table n'a pas de modifie_le : une mise à jour directe suffit.
        await contexte.DemandesVerification
            .Where(d => d.Id == demandeId)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.EnvoyeLe, envoyeLe));
    }

    public async Task<ActiviteVerification> ObtenirActiviteAsync(Guid utilisateurId, string courriel, DateTimeOffset depuis)
    {
        await using var contexte = await _fabrique.CreateDbContextAsync();

        var recentes = contexte.DemandesVerification
            .AsNoTracking()
            .Where(d => d.CreeLe >= depuis);

        var duCompte = recentes.Where(d => d.UtilisateurId == utilisateurId);
        var derniere = await duCompte.MaxAsync(d => (DateTimeOffset?)d.CreeLe);
        var nombreDuCompte = await duCompte.CountAsync();
        var nombreVersAdresse = await recentes.CountAsync(d => d.Courriel == courriel);

        return new ActiviteVerification(derniere, nombreDuCompte, nombreVersAdresse);
    }
}
