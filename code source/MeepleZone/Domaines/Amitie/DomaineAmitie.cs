using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie;

public class DomaineAmitie(
    IGestionnaireRequete<TraiterDemandeReponse, AccepterDemandeRequete> gestionnaireAccepterDemande,
    IGestionnaireRequete<AnnulerDemandeReponse, AnnulerDemandeRequete> gestionnaireAnnulerDemande,
    IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCodeRequete> gestionnaireEnvoyerDemandeParCode,
    IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCourrielRequete> gestionnaireEnvoyerDemandeParCourriel,
    IGestionnaireRequete<TraiterDemandeReponse, IgnorerDemandeRequete> gestionnaireIgnorerDemande,
    IGestionnaireRequete<ListerAmisReponse, ListerAmisRequete> gestionnaireListerAmis,
    IGestionnaireRequete<ListerDemandesEnvoyeesReponse, ListerDemandesEnvoyeesRequete> gestionnaireListerDemandesEnvoyees,
    IGestionnaireRequete<ListerDemandesRecuesReponse, ListerDemandesRecuesRequete> gestionnaireListerDemandesRecues,
    IGestionnaireRequete<TraiterDemandeReponse, RejeterDemandeRequete> gestionnaireRejeterDemande,
    IGestionnaireRequete<RetirerAmiReponse, RetirerAmiRequete> gestionnaireRetirerAmi)
    : IDomaineAmitie
{
    private readonly IGestionnaireRequete<TraiterDemandeReponse, AccepterDemandeRequete> _gestionnaireAccepterDemande = gestionnaireAccepterDemande;

    private readonly IGestionnaireRequete<AnnulerDemandeReponse, AnnulerDemandeRequete> _gestionnaireAnnulerDemande = gestionnaireAnnulerDemande;

    private readonly IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCodeRequete> _gestionnaireEnvoyerDemandeParCode = gestionnaireEnvoyerDemandeParCode;

    private readonly IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCourrielRequete> _gestionnaireEnvoyerDemandeParCourriel = gestionnaireEnvoyerDemandeParCourriel;

    private readonly IGestionnaireRequete<TraiterDemandeReponse, IgnorerDemandeRequete> _gestionnaireIgnorerDemande = gestionnaireIgnorerDemande;

    private readonly IGestionnaireRequete<ListerAmisReponse, ListerAmisRequete> _gestionnaireListerAmis = gestionnaireListerAmis;

    private readonly IGestionnaireRequete<ListerDemandesEnvoyeesReponse, ListerDemandesEnvoyeesRequete> _gestionnaireListerDemandesEnvoyees = gestionnaireListerDemandesEnvoyees;

    private readonly IGestionnaireRequete<ListerDemandesRecuesReponse, ListerDemandesRecuesRequete> _gestionnaireListerDemandesRecues = gestionnaireListerDemandesRecues;

    private readonly IGestionnaireRequete<TraiterDemandeReponse, RejeterDemandeRequete> _gestionnaireRejeterDemande = gestionnaireRejeterDemande;

    private readonly IGestionnaireRequete<RetirerAmiReponse, RetirerAmiRequete> _gestionnaireRetirerAmi = gestionnaireRetirerAmi;

    public Task<TraiterDemandeReponse> AccepterDemandeAsync(AccepterDemandeRequete requete)
    {
        return _gestionnaireAccepterDemande.TraiterAsync(requete);
    }

    public Task<AnnulerDemandeReponse> AnnulerDemandeAsync(AnnulerDemandeRequete requete)
    {
        return _gestionnaireAnnulerDemande.TraiterAsync(requete);
    }

    public Task<EnvoyerDemandeReponse> EnvoyerDemandeParCodeAsync(EnvoyerDemandeParCodeRequete requete)
    {
        return _gestionnaireEnvoyerDemandeParCode.TraiterAsync(requete);
    }

    public Task<EnvoyerDemandeReponse> EnvoyerDemandeParCourrielAsync(EnvoyerDemandeParCourrielRequete requete)
    {
        return _gestionnaireEnvoyerDemandeParCourriel.TraiterAsync(requete);
    }

    public Task<TraiterDemandeReponse> IgnorerDemandeAsync(IgnorerDemandeRequete requete)
    {
        return _gestionnaireIgnorerDemande.TraiterAsync(requete);
    }

    public Task<ListerAmisReponse> ListerAmisAsync(ListerAmisRequete requete)
    {
        return _gestionnaireListerAmis.TraiterAsync(requete);
    }

    public Task<ListerDemandesEnvoyeesReponse> ListerDemandesEnvoyeesAsync(ListerDemandesEnvoyeesRequete requete)
    {
        return _gestionnaireListerDemandesEnvoyees.TraiterAsync(requete);
    }

    public Task<ListerDemandesRecuesReponse> ListerDemandesRecuesAsync(ListerDemandesRecuesRequete requete)
    {
        return _gestionnaireListerDemandesRecues.TraiterAsync(requete);
    }

    public Task<TraiterDemandeReponse> RejeterDemandeAsync(RejeterDemandeRequete requete)
    {
        return _gestionnaireRejeterDemande.TraiterAsync(requete);
    }

    public Task<RetirerAmiReponse> RetirerAmiAsync(RetirerAmiRequete requete)
    {
        return _gestionnaireRetirerAmi.TraiterAsync(requete);
    }
}
