using Microsoft.AspNetCore.Authorization;
using System;

namespace MeepleZone.Site.Authentification;

/// <summary>
/// Choisit l'adresse de retour à partir de la page affichée : la page dit s'il est utile d'y revenir, et
/// <see cref="UrlRetour"/> vérifie que l'adresse est sûre.
/// </summary>
public static class RetourDePage
{
    public static string Pour(Type? page, string chemin)
    {
        if (page is null
            || !(page.IsDefined(typeof(AuthorizeAttribute), inherit: true)
                || page.IsDefined(typeof(AccepteRetourAttribute), inherit: false)))
        {
            return UrlRetour.Defaut;
        }

        return UrlRetour.Valider(chemin);
    }
}
