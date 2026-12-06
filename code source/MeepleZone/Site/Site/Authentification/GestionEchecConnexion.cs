using System;
using System.Linq;
using System.Threading.Tasks;
using MeepleZone.Site.Authentification.Liaison;
using MeepleZone.Site.Authentification.PhotoConnexion;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MeepleZone.Site.Authentification;

/// <summary>
/// Traite l'échec du retour d'un fournisseur d'identité externe (Google, Microsoft) :
/// redirige vers la page de connexion au lieu de laisser l'exception produire une erreur 500.
/// </summary>
public static class GestionEchecConnexion
{
    // Codes renvoyés par les fournisseurs quand la personne refuse ou annule le consentement.
    private static readonly string[] CodesAnnulation = ["access_denied", "consent_required"];

    public static Task Traiter(RemoteFailureContext context)
    {
        if (context.Failure is CompteProbableException)
        {
            context.Response.Redirect(UrlCompteProbable(context));
            context.HandleResponse();
            return Task.CompletedTask;
        }

        var annulee = context.Failure is AuthenticationFailureException echec
            && CodesAnnulation.Any(code => echec.Message.StartsWith(code, StringComparison.Ordinal));

        // Une annulation est un choix de la personne; tout le reste est une vraie erreur à consigner.
        if (!annulee)
        {
            context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(GestionEchecConnexion))
                .LogWarning(context.Failure, "Échec de la connexion externe ({Fournisseur}).", context.Scheme.Name);
        }

        // Pendant une liaison, la personne est déjà connectée : retour au profil, pas à la page de connexion.
        if (GestionLiaisonCompte.EstLiaison(context.Properties))
        {
            context.Response.Redirect(annulee ? GestionLiaisonCompte.PageRetour : GestionLiaisonCompte.UrlRetour(ResultatLiaison.Echec, context.Scheme.Name));
            context.HandleResponse();
            return Task.CompletedTask;
        }

        // Même chose pour la photo demandée depuis le profil.
        if (GestionPhotoConnexion.LireConnexion(context.Properties) is not null)
        {
            context.Response.Redirect(annulee ? GestionPhotoConnexion.PageRetour : GestionPhotoConnexion.UrlRetour(ResultatPhotoConnexion.Echec, context.Scheme.Name));
            context.HandleResponse();
            return Task.CompletedTask;
        }

        // Le motif ne contient aucune donnée du fournisseur ni de la personne.
        context.Response.Redirect(annulee ? "/connexion-requise?motif=annulee" : "/connexion-requise?motif=erreur");

        // Sans cet appel, l'exception serait quand même levée après la redirection.
        context.HandleResponse();
        return Task.CompletedTask;
    }

    // Le fournisseur vient de la liste fermée (jamais d'un texte libre) et la page de retour est revalidée :
    // aucune donnée de la personne (courriel, nom) ne voyage dans l'adresse.
    private static string UrlCompteProbable(RemoteFailureContext context)
    {
        var url = "/connexion-requise?motif=compte-probable";
        var fournisseur = FournisseursConnexion.Trouver(context.Scheme.Name);

        if (fournisseur is not null)
        {
            url += $"&fournisseur={fournisseur.Nom}";
        }

        // Sans propriétés (cas d'une exception levée par le site), l'exception porte l'adresse demandée.
        var retour = UrlRetour.Valider(context.Properties?.RedirectUri ?? (context.Failure as CompteProbableException)?.Retour);

        if (retour != UrlRetour.Defaut)
        {
            url += $"&retour={Uri.EscapeDataString(retour)}";
        }

        return url;
    }

    /// <summary>
    /// Refus explicite (<c>error=access_denied</c>), par exemple « Annuler » chez Google. ASP.NET Core ne passe pas
    /// par <see cref="Traiter"/> dans ce cas : il lève une exception générique, sans le code du fournisseur,
    /// et appelle plutôt cet événement dédié.
    /// </summary>
    public static Task TraiterRefus(AccessDeniedContext context)
    {
        var depuisLeProfil = GestionLiaisonCompte.EstLiaison(context.Properties)
            || GestionPhotoConnexion.LireConnexion(context.Properties) is not null;
        var urlRetour = depuisLeProfil ? GestionLiaisonCompte.PageRetour : "/connexion-requise?motif=annulee";

        context.Response.Redirect(urlRetour);
        context.HandleResponse();
        return Task.CompletedTask;
    }
}
