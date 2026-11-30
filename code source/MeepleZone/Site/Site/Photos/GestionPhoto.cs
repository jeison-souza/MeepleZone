using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Site.Photos;

/// <summary>
/// Route <c>/photos/{photoId}</c> : le contenu d'une photo de profil. Le domaine décide qui peut la voir; une photo
/// inexistante et une photo interdite donnent la même réponse (ADR 0019).
/// </summary>
public static class GestionPhoto
{
    public const string Route = "/photos/{photoId:guid}";

    /// <summary>Gardée un jour par le seul navigateur de la personne, pour que les droits soient revérifiés rapidement.</summary>
    private const string MiseEnCache = "private, max-age=86400";

    public static string Adresse(Guid photoId) => $"/photos/{photoId:D}";

    public static async Task<IResult> Traiter(Guid photoId, HttpResponse reponse, IDomaineCompte domaine)
    {
        var photo = await domaine.ObtenirPhotoAsync(new ObtenirPhotoRequete(photoId));

        if (photo is null)
        {
            // Une image absente ne doit pas être remplacée par la page « introuvable ».
            if (reponse.HttpContext.Features.Get<IStatusCodePagesFeature>() is { } pages)
            {
                pages.Enabled = false;
            }

            return Results.NotFound();
        }

        reponse.Headers[HeaderNames.CacheControl] = MiseEnCache;
        reponse.Headers[HeaderNames.XContentTypeOptions] = "nosniff";

        return Results.Bytes(photo.Contenu, photo.TypeContenu);
    }
}
