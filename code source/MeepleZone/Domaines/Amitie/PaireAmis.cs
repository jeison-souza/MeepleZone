using System;
using AmitieEntite = MeepleZone.Systeme.Entites.Amitie;

namespace MeepleZone.Domaines.Amitie;

/// <summary>
/// Une amitié n'existe qu'une fois : le plus petit identifiant est toujours le premier.
/// L'ordre de <see cref="Guid.CompareTo(Guid)"/> est celui du type <c>uuid</c> de PostgreSQL.
/// </summary>
public static class PaireAmis
{
    public static AmitieEntite Creer(Guid premier, Guid second)
    {
        var enOrdre = premier.CompareTo(second) < 0;

        return new AmitieEntite
        {
            UtilisateurAId = enOrdre ? premier : second,
            UtilisateurBId = enOrdre ? second : premier,
        };
    }
}
