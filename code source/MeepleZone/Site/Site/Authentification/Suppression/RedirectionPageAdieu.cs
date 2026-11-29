using System.Security.Claims;

namespace MeepleZone.Site.Authentification.Suppression;

/// <summary>
/// La page d'adieu s'affiche après la fermeture de la session. Une personne connectée qui l'ouvre (favori, lien,
/// historique) a un compte actif : elle est renvoyée à l'accueil.
/// </summary>
public static class RedirectionPageAdieu
{
    /// <summary>Adresse où envoyer la personne, ou <c>null</c> si la page d'adieu doit s'afficher.</summary>
    public static string? Destination(ClaimsPrincipal utilisateur)
    {
        return utilisateur.Identity?.IsAuthenticated == true ? UrlRetour.Defaut : null;
    }
}
