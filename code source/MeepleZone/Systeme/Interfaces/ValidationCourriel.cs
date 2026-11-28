using System.Net.Mail;

namespace MeepleZone.Systeme.Interfaces;

public static class ValidationCourriel
{
    public const int LongueurMaximale = 254;

    /// <summary>
    /// Retire les espaces aux extrémités et met en minuscules.
    /// </summary>
    public static string Normaliser(string? saisie)
    {
        return (saisie ?? string.Empty).Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Une seule adresse, sans nom ni espaces, avec un domaine qui comporte un point.
    /// La preuve que l'adresse existe relève de la vérification (ADR 0017).
    /// </summary>
    public static bool EstUnCourriel(string courriel)
    {
        if (courriel.Length > LongueurMaximale || !MailAddress.TryCreate(courriel, out var adresse))
        {
            return false;
        }

        var domaine = adresse.Host;
        return adresse.Address == courriel
            && domaine.Contains('.')
            && !domaine.StartsWith('.')
            && !domaine.EndsWith('.');
    }
}
