using Microsoft.Extensions.Caching.Memory;
using System;

namespace MeepleZone.Site.Photos;

/// <summary>
/// Photo reçue d'un fournisseur, gardée en mémoire entre le retour OAuth et la fenêtre de recadrage du profil. Elle est
/// propre à un utilisateur, ne sert qu'une fois et expire d'elle-même; rien n'est enregistré dans la base.
/// </summary>
public sealed class PhotosEnAttente(IMemoryCache cache)
{
    public static readonly TimeSpan Duree = TimeSpan.FromMinutes(5);

    private readonly IMemoryCache _cache = cache;

    public void Deposer(Guid utilisateurId, byte[] contenu)
    {
        _cache.Set(Cle(utilisateurId), contenu, Duree);
    }

    /// <summary>Retourne la photo en attente et l'oublie, ou <c>null</c> s'il n'y en a pas.</summary>
    public byte[]? Prendre(Guid utilisateurId)
    {
        var cle = Cle(utilisateurId);

        if (!_cache.TryGetValue(cle, out byte[]? contenu))
        {
            return null;
        }

        _cache.Remove(cle);

        return contenu;
    }

    private static (Type, Guid) Cle(Guid utilisateurId) => (typeof(PhotosEnAttente), utilisateurId);
}
