using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.WebUtilities;
using System.Threading.Tasks;

namespace MeepleZone.Site.Authentification.Extensions;

public static class OAuthOptionsExtensions
{
    /// <summary>
    /// Demande au fournisseur d'afficher le choix du compte, même quand une seule session est ouverte dans le navigateur.
    /// </summary>
    /// <remarks>
    /// Le paramètre est ajouté à la redirection : le gestionnaire de Microsoft ignore
    /// <see cref="OAuthOptions.AdditionalAuthorizationParameters"/>.
    /// </remarks>
    public static OAuthOptions ProposerChoixDuCompte(this OAuthOptions options)
    {
        options.Events.OnRedirectToAuthorizationEndpoint = contexte =>
        {
            contexte.Response.Redirect(QueryHelpers.AddQueryString(contexte.RedirectUri, "prompt", "select_account"));

            return Task.CompletedTask;
        };

        return options;
    }
}
