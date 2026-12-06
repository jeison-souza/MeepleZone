using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Site.Authentification.Liaison;
using MeepleZone.Site.Authentification.PhotoConnexion;
using MeepleZone.Site.Photos;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Site.Authentification;

/// <summary>
/// Crochet <c>OnCreatingTicket</c> des fournisseurs OAuth : délègue au domaine <c>Compte</c> et remplace
/// l'identité du fournisseur par celle de l'utilisateur de la base avant la création du cookie.
/// </summary>
public static class GestionConnexionCompte
{
    // Clé et valeur du marqueur de création forcée (AuthenticationProperties.Items). Seule cette valeur exacte est acceptée.
    public const string CleForcerCreation = "ForcerCreation";

    public const string ValeurForcerCreation = "true";

    public static async Task Traiter(OAuthCreatingTicketContext context)
    {
        // Liaison à un compte déjà connecté : tout se fait au retour (GestionLiaisonCompte), sans créer ni trouver d'utilisateur.
        // Même chose pour la photo demandée depuis le profil (GestionPhotoConnexion).
        if (GestionLiaisonCompte.EstLiaison(context.Properties) || GestionPhotoConnexion.LireConnexion(context.Properties) is not null)
        {
            // Le jeton n'existe que pendant ce crochet : la reprise de la photo se prépare ici.
            ReprisePhotoFournisseur.Preparer(context);

            return;
        }

        var forcerCreation = context.Properties.Items.TryGetValue(CleForcerCreation, out var valeur) && valeur == ValeurForcerCreation;
        var requete = new ExtracteurRevendications().Extraire(context.Scheme.Name, context.Principal!, forcerCreation);
        var domaine = context.HttpContext.RequestServices.GetRequiredService<IDomaineCompte>();

        var reponse = await domaine.GererConnexionAsync(requete);

        switch (reponse.Statut)
        {
            case StatutConnexion.Connecte when reponse.Utilisateur is not null:
                context.Principal = new ConstructeurIdentite().Construire(reponse.Utilisateur, context.Scheme.Name);

                // Seul un compte qui vient d'être créé reprend la photo : une connexion ordinaire ne la change jamais.
                if (reponse.CompteCree)
                {
                    // Le cookie n'existe pas encore : le domaine lit l'utilisateur de la requête.
                    context.HttpContext.User = context.Principal;
                    ReprisePhotoFournisseur.Preparer(context);
                    await ReprisePhotoFournisseur.ReprendreSiAucuneAsync(context.HttpContext);
                }

                break;
            case StatutConnexion.CompteProbable:
                throw new CompteProbableException(context.Properties.RedirectUri);
            default:
                throw new InvalidOperationException("Réponse de connexion inattendue.");
        }
    }
}
