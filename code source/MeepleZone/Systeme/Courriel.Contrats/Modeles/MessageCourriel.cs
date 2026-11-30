using System.Collections.Generic;

namespace MeepleZone.Systeme.Courriel.Contrats.Modeles;

/// <summary>
/// Courriel prêt à partir, indépendant du service d'envoi. La version texte et la version HTML disent la même chose.
/// </summary>
public record MessageCourriel(string Destinataire, string Sujet, string Texte, string Html)
{
    /// <summary>Images jointes au message et désignées dans le HTML par <c>cid:</c>.</summary>
    public IReadOnlyList<ImageCourriel> Images { get; init; } = [];
}
