using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Systeme.Entites;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie;

public interface IEnvoiDemande
{
    /// <summary>
    /// Applique les règles communes aux demandes par code et par courriel, puis crée la demande s'il y a lieu.
    /// Le demandeur et la personne visée, quand elle est établie, sont déjà renseignés dans la demande.
    /// Le courriel, s'il y en a un, ne part que si la demande est créée.
    /// </summary>
    Task<StatutEnvoiDemande> EnvoyerAsync(DemandeAmitie demande, CourrielDemande? courriel);
}
