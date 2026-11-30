using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Courriel.Contrats;

public interface IEnvoiCourriel
{
    /// <summary>
    /// Envoie le message. Retourne faux quand l'envoi n'a pas réussi, sans lever d'exception.
    /// </summary>
    Task<bool> EnvoyerAsync(MessageCourriel message);
}
