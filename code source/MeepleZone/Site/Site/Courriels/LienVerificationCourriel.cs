using Microsoft.AspNetCore.DataProtection;
using System;
using System.Security.Cryptography;

namespace MeepleZone.Site.Courriels;

/// <summary>
/// Lien de vérification du courriel (ADR 0017) : il ne contient que l'identifiant de la demande, chiffré et signé par la
/// protection des données d'ASP.NET Core. L'échéance n'est pas dans le lien : elle vient de la demande enregistrée.
/// </summary>
public class LienVerificationCourriel
{
    /// <summary>Page qui reçoit la confirmation.</summary>
    public const string Chemin = "/verification-courriel";

    /// <summary>Paramètre d'adresse qui porte l'identifiant protégé.</summary>
    public const string Parametre = "lien";

    // Sépare ces valeurs des autres usages des mêmes clés (cookie, antiforgery) : l'une ne peut pas passer pour l'autre.
    private const string Usage = "MeepleZone.VerificationCourriel";

    private readonly IDataProtector _protecteur;

    public LienVerificationCourriel(IDataProtectionProvider fournisseur)
    {
        _protecteur = fournisseur.CreateProtector(Usage);
    }

    public string Construire(Uri adresseSite, Guid demandeId)
    {
        var valeur = _protecteur.Protect(demandeId.ToString("N"));

        return $"{adresseSite.GetLeftPart(UriPartial.Authority)}{Chemin}?{Parametre}={Uri.EscapeDataString(valeur)}";
    }

    /// <summary>
    /// Retourne l'identifiant de la demande, ou rien quand la valeur est absente, modifiée ou protégée avec d'autres clés.
    /// </summary>
    public Guid? Lire(string? valeur)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            return null;
        }

        try
        {
            return Guid.TryParseExact(_protecteur.Unprotect(valeur), "N", out var demandeId) ? demandeId : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
