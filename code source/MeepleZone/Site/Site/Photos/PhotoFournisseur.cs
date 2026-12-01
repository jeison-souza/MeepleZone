using MeepleZone.Domaines.Compte.Contrats.Constantes;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MeepleZone.Site.Photos;

/// <summary>
/// Télécharge la photo du compte chez le fournisseur de connexion, pendant le retour OAuth, seul moment où le jeton est
/// disponible (il n'est pas conservé). Le contenu obtenu passe ensuite par le même traitement qu'une photo téléversée.
/// </summary>
public static class PhotoFournisseur
{
    // Seul serveur accepté pour l'adresse de photo reçue de Google : le site ne suit pas une adresse quelconque.
    private const string ServeurPhotosGoogle = "lh3.googleusercontent.com";

    // Google annonce une vignette de 96 pixels; la même adresse sert une image plus grande.
    private const string TailleAnnoncee = "=s96-c";

    private const string TailleDemandee = "=s512-c";

    private const string AdressePhotoMicrosoft = "https://graph.microsoft.com/v1.0/me/photo/$value";

    public static readonly TimeSpan DelaiMaximal = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Retourne le contenu de la photo, ou <c>null</c> quand le compte n'en a pas ou qu'elle dépasse la taille permise.
    /// Les erreurs de réseau et le dépassement du délai remontent à l'appelant.
    /// </summary>
    public static async Task<byte[]?> TelechargerAsync(
        HttpClient client,
        string fournisseur,
        JsonElement compte,
        string? jeton,
        CancellationToken annulation)
    {
        using var requete = CreerRequete(fournisseur, compte, jeton);

        if (requete is null)
        {
            return null;
        }

        using var delai = CancellationTokenSource.CreateLinkedTokenSource(annulation);
        delai.CancelAfter(DelaiMaximal);

        using var reponse = await client.SendAsync(requete, HttpCompletionOption.ResponseHeadersRead, delai.Token);

        if (reponse.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        reponse.EnsureSuccessStatusCode();

        if (reponse.Content.Headers.ContentLength > LimitesPhoto.TailleMaximaleOctets)
        {
            return null;
        }

        await using var flux = await reponse.Content.ReadAsStreamAsync(delai.Token);

        return await LireAvecLimiteAsync(flux, delai.Token);
    }

    private static HttpRequestMessage? CreerRequete(string fournisseur, JsonElement compte, string? jeton)
    {
        if (fournisseur == GoogleDefaults.AuthenticationScheme)
        {
            return AdresseGoogle(compte) is { } adresse ? new HttpRequestMessage(HttpMethod.Get, adresse) : null;
        }

        if (fournisseur == MicrosoftAccountDefaults.AuthenticationScheme && !string.IsNullOrEmpty(jeton))
        {
            var requete = new HttpRequestMessage(HttpMethod.Get, AdressePhotoMicrosoft);
            requete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jeton);

            return requete;
        }

        return null;
    }

    private static Uri? AdresseGoogle(JsonElement compte)
    {
        if (compte.ValueKind != JsonValueKind.Object
            || !compte.TryGetProperty("picture", out var propriete)
            || propriete.ValueKind != JsonValueKind.String
            || !Uri.TryCreate(propriete.GetString(), UriKind.Absolute, out var adresse)
            || adresse.Scheme != Uri.UriSchemeHttps
            || adresse.Host != ServeurPhotosGoogle
            || !adresse.IsDefaultPort)
        {
            return null;
        }

        var texte = adresse.AbsoluteUri;

        return texte.EndsWith(TailleAnnoncee, StringComparison.Ordinal)
            ? new Uri(texte[..^TailleAnnoncee.Length] + TailleDemandee)
            : adresse;
    }

    // La longueur annoncée peut manquer ou être fausse : la lecture s'arrête dès que la limite est dépassée.
    private static async Task<byte[]?> LireAvecLimiteAsync(Stream flux, CancellationToken annulation)
    {
        using var contenu = new MemoryStream();
        var tampon = new byte[81920];
        int lus;

        while ((lus = await flux.ReadAsync(tampon, annulation)) > 0)
        {
            if (contenu.Length + lus > LimitesPhoto.TailleMaximaleOctets)
            {
                return null;
            }

            contenu.Write(tampon, 0, lus);
        }

        return contenu.Length == 0 ? null : contenu.ToArray();
    }
}
