using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Site.Photos;

/// <summary>
/// Reprise automatique de la photo du fournisseur. Elle n'est jamais indispensable : un échec est journalisé, sans
/// bloquer la connexion ni l'ajout du fournisseur.
/// </summary>
public static class ReprisePhotoFournisseur
{
    private static readonly object CleTelechargement = new();

    /// <summary>
    /// À appeler dans <c>OnCreatingTicket</c>. Garde, pour la durée de la requête seulement, de quoi télécharger la
    /// photo; rien n'est demandé au fournisseur tant que la reprise n'est pas décidée.
    /// </summary>
    public static void Preparer(OAuthCreatingTicketContext context)
    {
        var client = context.Backchannel;
        var fournisseur = context.Scheme.Name;
        // Le document reçu du fournisseur est libéré après ce crochet : il faut en garder une copie.
        var compte = context.User.Clone();
        var jeton = context.AccessToken;
        var annulation = context.HttpContext.RequestAborted;

        Func<Task<byte[]?>> telecharger = () => PhotoFournisseur.TelechargerAsync(client, fournisseur, compte, jeton, annulation);
        context.HttpContext.Items[CleTelechargement] = telecharger;
    }

    /// <summary>
    /// Télécharge la photo préparée; <c>null</c> s'il n'y en a pas. Les erreurs remontent à l'appelant.
    /// </summary>
    public static Task<byte[]?> TelechargerPrepareeAsync(HttpContext http)
    {
        return Preparee(http) is { } telecharger ? telecharger() : Task.FromResult<byte[]?>(null);
    }

    /// <summary>
    /// Reprend la photo préparée, seulement si le compte courant (<c>HttpContext.User</c>) n'en a aucune.
    /// </summary>
    public static async Task ReprendreSiAucuneAsync(HttpContext http)
    {
        if (Preparee(http) is not { } telecharger)
        {
            return;
        }

        try
        {
            var domaine = http.RequestServices.GetRequiredService<IDomaineCompte>();
            var profil = await domaine.ObtenirProfilAsync(new ObtenirProfilRequete());

            if (profil is null || profil.PhotoId is not null || await telecharger() is not { } contenu)
            {
                return;
            }

            var reponse = await domaine.ModifierPhotoAsync(new ModifierPhotoRequete(contenu));

            if (reponse.Statut != StatutModificationPhoto.Modifiee)
            {
                Journal(http).LogInformation("Photo du fournisseur non reprise : {Statut}.", reponse.Statut);
            }
        }
        catch (Exception exception)
        {
            Journal(http).LogWarning(exception, "Reprise de la photo du fournisseur impossible.");
        }
    }

    private static Func<Task<byte[]?>>? Preparee(HttpContext http)
    {
        return http.Items.TryGetValue(CleTelechargement, out var valeur) ? valeur as Func<Task<byte[]?>> : null;
    }

    private static ILogger Journal(HttpContext http)
    {
        return http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(ReprisePhotoFournisseur));
    }
}
