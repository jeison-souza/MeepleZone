using MeepleZone.Systeme.Courriel.Contrats;
using Microsoft.AspNetCore.DataProtection;
using System;
using System.Security.Cryptography;

namespace MeepleZone.Site.Courriels;

/// <summary>
/// Lien de vérification du courriel (ADR 0017) : il ne contient que l'identifiant de la demande, chiffré et signé par la
/// protection des données d'ASP.NET Core. L'échéance n'est pas dans le lien : elle vient de la demande enregistrée.
/// </summary>
public class LienVerificationCourriel : ILienVerificationCourriel
{
    /// <summary>Page qui reçoit la confirmation.</summary>
    public const string Chemin = "/verification-courriel";

    /// <summary>Paramètre d'adresse qui porte l'identifiant protégé.</summary>
    public const string Parametre = "lien";

    // Sépare ces valeurs des autres usages des mêmes clés (cookie, antiforgery) : l'une ne peut pas passer pour l'autre.
    private const string Usage = "MeepleZone.VerificationCourriel";

    private readonly IDataProtector _protecteur;
    private readonly Uri? _adresseSite;

    /// <param name="fournisseur">Protection des données.</param>
    /// <param name="adresseSite">
    /// Adresse du site, lue dans la configuration (jamais dans la requête, qu'un tiers peut forger). Elle n'est absente
    /// que si aucun envoi n'est possible : le lien reste alors relatif et ne part pas.
    /// </param>
    public LienVerificationCourriel(IDataProtectionProvider fournisseur, Uri? adresseSite)
    {
        _protecteur = fournisseur.CreateProtector(Usage);
        _adresseSite = adresseSite;
    }

    public string Construire(Guid demandeId)
    {
        var valeur = _protecteur.Protect(demandeId.ToString("N"));

        return $"{_adresseSite?.GetLeftPart(UriPartial.Authority)}{Chemin}?{Parametre}={Uri.EscapeDataString(valeur)}";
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
