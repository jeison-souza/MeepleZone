using System;

namespace MeepleZone.Systeme.Courriel.Contrats;

public interface ILienVerificationCourriel
{
    /// <summary>
    /// Construit le lien qui désigne la demande de vérification. La protection du lien revient à l'implémentation.
    /// </summary>
    string Construire(Guid demandeId);
}
