using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Site.Authentification.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MeepleZone.Site.Authentification.Actualisation;

/// <summary>
/// Route <c>/compte/actualiser-identite</c> : refait le cookie du compte avec les valeurs actuelles de la base (nom,
/// courriel). Le cookie ne change qu'à la connexion; après un changement de nom, cette route évite d'attendre la
/// suivante. Elle ne prend aucune valeur de la requête : tout vient de la session et du domaine.
/// </summary>
public static class GestionActualisationIdentite
{
    public const string Route = "/compte/actualiser-identite";

    public const string PageRetour = "/profil";

    public static async Task<IResult> Traiter(HttpContext http, IDomaineCompte domaine)
    {
        var utilisateur = http.User;
        var role = utilisateur.FindFirstValue(ClaimTypes.Role);

        if (utilisateur.Id() is not { } id || role is null)
        {
            return Results.LocalRedirect(PageRetour);
        }

        var profil = await domaine.ObtenirProfilAsync(new ObtenirProfilRequete());

        if (profil is not null)
        {
            var actuel = new UtilisateurConnecteDto(id, profil.NomAffichage, profil.Courriel, role);
            var schema = utilisateur.Identity?.AuthenticationType ?? CookieAuthenticationDefaults.AuthenticationScheme;
            var principal = new ConstructeurIdentite().Construire(actuel, schema);

            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        }

        return Results.LocalRedirect(PageRetour);
    }
}
