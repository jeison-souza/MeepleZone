using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Courriel;

/// <summary>
/// Hors développement, sans clé du service d'envoi : tout envoi répond qu'il est impossible.
/// </summary>
public class EnvoiCourrielIndisponible : IEnvoiCourriel
{
    public Task<bool> EnvoyerAsync(MessageCourriel message)
    {
        return Task.FromResult(false);
    }
}
