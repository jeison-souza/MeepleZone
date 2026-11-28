using System;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Interfaces;

public interface IEnvoiCourrielVerification
{
    /// <summary>
    /// Envoie à l'adresse le lien qui désigne la demande de vérification. La protection du lien revient à l'implémentation.
    /// Retourne faux quand l'envoi n'a pas réussi, sans lever d'exception.
    /// </summary>
    Task<bool> EnvoyerAsync(string courriel, Guid demandeId, TimeSpan dureeValidite);
}
