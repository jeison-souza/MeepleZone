using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Site.Authentification.Extensions;
using MeepleZone.Site.Photos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Site.Authentification.PhotoConnexion;

/// <summary>
/// Photo d'une connexion déjà liée, demandée depuis le profil. Le défi OAuth part de
/// <c>/photo-connexion/{fournisseur}/{connexionId}</c> avec la connexion visée dans les propriétés (protégées, donc non
/// falsifiables); au retour, <see cref="Traiter"/> vérifie que le compte choisi est bien celui de cette connexion et met
/// la photo en attente du recadrage. Rien n'est enregistré et le cookie n'est ni créé ni remplacé.
/// </summary>
public static class GestionPhotoConnexion
{
    public const string Route = "/photo-connexion/{fournisseur}/{connexionId:guid}";

    public const string CleConnexion = "PhotoConnexion";

    public const string PageRetour = "/profil";

    public static string Adresse(string fournisseur, Guid connexionId) => $"/photo-connexion/{fournisseur}/{connexionId}";

    // Paramètre du défi seulement : il n'entre pas dans l'état renvoyé par le fournisseur.
    private const string CleCourriel = "PhotoConnexionCourriel";

    public static AuthenticationProperties CreerProprietes(Guid connexionId, string? courriel = null)
    {
        var proprietes = new AuthenticationProperties { RedirectUri = PageRetour };
        proprietes.Items[CleConnexion] = connexionId.ToString("D");
        proprietes.SetParameter(CleCourriel, courriel);

        return proprietes;
    }

    /// <summary>Ajoute à l'adresse du fournisseur le compte attendu (<c>login_hint</c>), quand son courriel est connu.</summary>
    public static string DesignerLeCompte(string adresse, AuthenticationProperties proprietes)
    {
        return proprietes.GetParameter<string>(CleCourriel) is { Length: > 0 } courriel
            ? QueryHelpers.AddQueryString(adresse, "login_hint", courriel)
            : adresse;
    }

    /// <summary>
    /// Départ du défi : retrouve la connexion parmi celles de la session, pour désigner son compte au fournisseur.
    /// </summary>
    public static async Task<IResult> Demander(string fournisseur, Guid connexionId, IDomaineCompte domaine)
    {
        if (FournisseursConnexion.Trouver(fournisseur) is not { } connu)
        {
            return Results.NotFound();
        }

        var connexions = await domaine.ListerConnexionsAsync(new ListerConnexionsRequete());
        var connexion = connexions.FirstOrDefault(c => c.Id == connexionId && c.Fournisseur == connu.Nom);

        return connexion is null
            ? Results.NotFound()
            : Results.Challenge(CreerProprietes(connexion.Id, connexion.Courriel), [connu.Nom]);
    }

    /// <summary>Connexion visée par le défi, ou <c>null</c> s'il ne s'agit pas d'une demande de photo.</summary>
    public static Guid? LireConnexion(AuthenticationProperties? proprietes)
    {
        return proprietes is not null
            && proprietes.Items.TryGetValue(CleConnexion, out var valeur)
            && Guid.TryParseExact(valeur, "D", out var id)
                ? id
                : null;
    }

    /// <summary>Adresse du profil avec l'issue; le fournisseur vient de la liste fermée, jamais d'un texte libre.</summary>
    public static string UrlRetour(ResultatPhotoConnexion resultat, string? fournisseur)
    {
        var url = $"{PageRetour}?{ResultatPhotoConnexionExtensions.Parametre}={resultat.Valeur()}";

        if (FournisseursConnexion.Trouver(fournisseur) is { } connu)
        {
            url += $"&fournisseur={connu.Nom}";
        }

        return url;
    }

    /// <summary>Crochet <c>OnTicketReceived</c> : ne fait rien hors demande de photo.</summary>
    public static async Task Traiter(TicketReceivedContext context)
    {
        if (LireConnexion(context.Properties) is not { } connexionId)
        {
            return;
        }

        var fournisseur = context.Scheme.Name;
        var resultat = ResultatPhotoConnexion.Echec;

        try
        {
            // Sur l'adresse de retour du fournisseur, l'utilisateur n'est pas encore chargé : on lit le cookie.
            var cookie = await context.HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            if (!cookie.Succeeded || cookie.Principal?.Id() is not { } utilisateurId)
            {
                context.Response.Redirect("/connexion-requise");
                context.HandleResponse();

                return;
            }

            context.HttpContext.User = cookie.Principal;
            resultat = await ObtenirAsync(context, connexionId, utilisateurId);
        }
        catch (Exception exception)
        {
            context.HttpContext.RequestServices
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(GestionPhotoConnexion))
                .LogWarning(exception, "Photo du fournisseur {Fournisseur} impossible à obtenir.", fournisseur);
        }

        context.Response.Redirect(UrlRetour(resultat, fournisseur));

        // Évite la création du cookie du fournisseur : l'utilisateur reste connecté avec son compte.
        context.HandleResponse();
    }

    private static async Task<ResultatPhotoConnexion> ObtenirAsync(TicketReceivedContext context, Guid connexionId, Guid utilisateurId)
    {
        var services = context.HttpContext.RequestServices;
        var externe = new ExtracteurRevendications().Extraire(context.Scheme.Name, context.Principal!, false);
        var domaine = services.GetRequiredService<IDomaineCompte>();

        var statut = await domaine.VerifierConnexionAsync(
            new VerifierConnexionRequete(connexionId, externe.Fournisseur, externe.IdentifiantCompteExterne));

        if (statut != StatutVerificationConnexion.Correspond)
        {
            return statut == StatutVerificationConnexion.AutreCompte
                ? ResultatPhotoConnexion.AutreCompte
                : ResultatPhotoConnexion.Echec;
        }

        if (await ReprisePhotoFournisseur.TelechargerPrepareeAsync(context.HttpContext) is not { } contenu)
        {
            return ResultatPhotoConnexion.Aucune;
        }

        services.GetRequiredService<PhotosEnAttente>().Deposer(utilisateurId, contenu);

        return ResultatPhotoConnexion.Prete;
    }
}
