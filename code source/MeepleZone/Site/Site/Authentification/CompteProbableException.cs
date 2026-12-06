using System;

namespace MeepleZone.Site.Authentification;

public sealed class CompteProbableException : Exception
{
    /// <param name="retour">
    /// L'adresse demandée avant la connexion. L'exception la transporte, parce qu'ASP.NET Core ne transmet pas les
    /// propriétés du défi à <c>OnRemoteFailure</c> quand l'échec est une exception levée par un crochet.
    /// </param>
    public CompteProbableException(string? retour = null) : base("Un compte existe peut-être déjà.")
    {
        Retour = retour;
    }

    public string? Retour { get; }
}
