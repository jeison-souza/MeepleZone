using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Depots.Modeles;
using MeepleZone.Systeme.Entites;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Donnees.Depots;

public class DepotVerification(IDbContextFactory<MeepleZoneContexte> fabrique) : IDepotVerification
{
    private const string CleEtrangereUtilisateur = "fk_demande_verification_utilisateur_utilisateur_id";

    private readonly IDbContextFactory<MeepleZoneContexte> _fabrique = fabrique;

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
