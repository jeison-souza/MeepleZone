using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Systeme.Entites;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie;

public interface IEnvoiDemande
{
    /// <summary>
    /// Applique les règles communes aux demandes par code et par courriel, puis crée la demande s'il y a lieu.
    /// Le demandeur et la personne visée, quand elle est établie, sont déjà renseignés dans la demande.
    /// </summary>
    Task<StatutEnvoiDemande> EnvoyerAsync(DemandeAmitie demande);
}
