using MeepleZone.Site.Authentification.PhotoConnexion;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.WebUtilities;
using System.Threading.Tasks;

namespace MeepleZone.Site.Authentification.Extensions;

public static class OAuthOptionsExtensions
{
    /// <summary>
    /// Demande au fournisseur d'afficher le choix du compte, même quand une seule session est ouverte dans le navigateur.
    /// Pour la photo d'une connexion, le compte est déjà connu : il est plutôt désigné au fournisseur, qui peut alors
    /// revenir sans rien demander si sa session est ouverte.
    /// </summary>
    /// <remarks>
    /// Les paramètres sont ajoutés à la redirection : le gestionnaire de Microsoft ignore
    /// <see cref="OAuthOptions.AdditionalAuthorizationParameters"/>.
    /// </remarks>
    public static OAuthOptions ProposerChoixDuCompte(this OAuthOptions options)
    {
        options.Events.OnRedirectToAuthorizationEndpoint = contexte =>
        {
            // Sans courriel connu, le fournisseur choisit lui-même; le compte reste vérifié au retour.
            var adresse = GestionPhotoConnexion.LireConnexion(contexte.Properties) is null
                ? QueryHelpers.AddQueryString(contexte.RedirectUri, "prompt", "select_account")
                : GestionPhotoConnexion.DesignerLeCompte(contexte.RedirectUri, contexte.Properties);

            contexte.Response.Redirect(adresse);

            return Task.CompletedTask;
        };

        return options;
    }
}
