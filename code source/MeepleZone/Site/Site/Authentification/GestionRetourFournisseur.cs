using MeepleZone.Site.Authentification.Liaison;
using MeepleZone.Site.Authentification.PhotoConnexion;
using Microsoft.AspNetCore.Authentication;
using System.Threading.Tasks;

namespace MeepleZone.Site.Authentification;

/// <summary>
/// Crochet <c>OnTicketReceived</c> des fournisseurs : confie le retour à l'action demandée depuis le profil. Chacune ne
/// traite que son propre marqueur; sans marqueur, la connexion ordinaire suit son cours.
/// </summary>
public static class GestionRetourFournisseur
{
    public static async Task Traiter(TicketReceivedContext context)
    {
        await GestionLiaisonCompte.Traiter(context);
        await GestionPhotoConnexion.Traiter(context);
    }
}
