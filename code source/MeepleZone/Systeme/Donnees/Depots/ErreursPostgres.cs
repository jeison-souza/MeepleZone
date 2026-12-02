using Microsoft.EntityFrameworkCore;
using Npgsql;
using System;

namespace MeepleZone.Systeme.Donnees.Depots;

/// <summary>Lecture des erreurs de PostgreSQL que les dépôts traduisent en résultats.</summary>
internal static class ErreursPostgres
{
    /// <summary>Une écriture simultanée a fait échouer la transaction : la personne peut réessayer.</summary>
    public static bool EstUneEcritureConcurrente(Exception ex)
    {
        return ex is DbUpdateConcurrencyException
            || TrouverErreur(ex) is { SqlState: PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected };
    }

    // EF Core enveloppe les erreurs passagères : l'erreur de PostgreSQL peut être profonde.
    public static PostgresException? TrouverErreur(Exception? ex)
    {
        while (ex != null && ex is not PostgresException)
        {
            ex = ex.InnerException;
        }

        return ex as PostgresException;
    }
}
