using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie;

public interface IDomaineAmitie
{
    Task<TraiterDemandeReponse> AccepterDemandeAsync(AccepterDemandeRequete requete);

    Task<AnnulerDemandeReponse> AnnulerDemandeAsync(AnnulerDemandeRequete requete);

    Task<EnvoyerDemandeReponse> EnvoyerDemandeParCodeAsync(EnvoyerDemandeParCodeRequete requete);

    Task<EnvoyerDemandeReponse> EnvoyerDemandeParCourrielAsync(EnvoyerDemandeParCourrielRequete requete);

    Task<TraiterDemandeReponse> IgnorerDemandeAsync(IgnorerDemandeRequete requete);

    Task<ListerAmisReponse> ListerAmisAsync(ListerAmisRequete requete);

    Task<ListerDemandesEnvoyeesReponse> ListerDemandesEnvoyeesAsync(ListerDemandesEnvoyeesRequete requete);

    Task<ListerDemandesRecuesReponse> ListerDemandesRecuesAsync(ListerDemandesRecuesRequete requete);

    Task<TraiterDemandeReponse> RejeterDemandeAsync(RejeterDemandeRequete requete);

    Task<RetirerAmiReponse> RetirerAmiAsync(RetirerAmiRequete requete);
}
