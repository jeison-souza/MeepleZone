using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Site.Courriels;

/// <summary>
/// Hors développement, sans clé du service d'envoi : toute demande de vérification répond que l'envoi est impossible.
/// </summary>
public class EnvoiCourrielVerificationIndisponible : IEnvoiCourrielVerification
{
    public Task<bool> EnvoyerAsync(string courriel, Guid demandeId, TimeSpan dureeValidite)
    {
        return Task.FromResult(false);
    }
}
