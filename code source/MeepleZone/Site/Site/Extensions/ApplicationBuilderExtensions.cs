using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using System.Threading.Tasks;

namespace MeepleZone.Site.Extensions;

public static class ApplicationBuilderExtensions
{
    public const string EnTeteReferrerPolicy = "Referrer-Policy";

    /// <summary>
    /// Ajoute à toutes les réponses <c>X-Content-Type-Options: nosniff</c> (le navigateur ne devine pas le type d'un
    /// contenu) et <c>Referrer-Policy: strict-origin-when-cross-origin</c> (un autre site ne reçoit que l'origine,
    /// jamais le chemin ni la requête). Les en-têtes sont posés au moment de l'envoi : la page d'erreur, qui efface la
    /// réponse commencée, les porte aussi.
    /// </summary>
    public static IApplicationBuilder UtiliserEnTetesSecurite(this IApplicationBuilder app)
    {
        return app.Use((contexte, suivant) =>
        {
            contexte.Response.OnStarting(AjouterEnTetesSecurite, contexte.Response);

            return suivant(contexte);
        });
    }

    /// <summary>
    /// Réserve la page de statut (<c>/introuvable</c>) aux requêtes GET et HEAD; à placer juste après
    /// <c>UseStatusCodePagesWithReExecute</c>. La page est obtenue en rejouant la requête : pour un POST refusé faute de
    /// jeton antiforgery, le formulaire serait relu, ce qui lève une exception et change le 400 en 500.
    /// </summary>
    public static IApplicationBuilder LimiterPagesDeStatutALaLecture(this IApplicationBuilder app)
    {
        return app.Use((contexte, suivant) =>
        {
            var methode = contexte.Request.Method;

            if (!HttpMethods.IsGet(methode) && !HttpMethods.IsHead(methode)
                && contexte.Features.Get<IStatusCodePagesFeature>() is { } pagesDeStatut)
            {
                pagesDeStatut.Enabled = false;
            }

            return suivant(contexte);
        });
    }

    private static Task AjouterEnTetesSecurite(object etat)
    {
        var entetes = ((HttpResponse)etat).Headers;
        entetes[HeaderNames.XContentTypeOptions] = "nosniff";
        entetes[EnTeteReferrerPolicy] = "strict-origin-when-cross-origin";

        return Task.CompletedTask;
    }
}
