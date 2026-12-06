using MeepleZone.Systeme.Entites;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie;

public interface IAvisDemande
{
    /// <summary>
    /// Envoie le courriel d'une demande qui vient d'être créée, si les limites quotidiennes le permettent. Un envoi
    /// impossible ou qui échoue ne change rien à la demande.
    /// </summary>
    Task EnvoyerAsync(DemandeAmitie demande, CourrielDemande courriel);
}
