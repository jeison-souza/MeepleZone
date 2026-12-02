using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte;

public class DomaineCompte(
    IGestionnaireRequete<ConfirmerCourrielReponse, ConfirmerCourrielRequete> gestionnaireConfirmerCourriel,
    IGestionnaireRequete<DemanderVerificationCourrielReponse, DemanderVerificationCourrielRequete> gestionnaireDemanderVerificationCourriel,
    IGestionnaireRequete<EnregistrerCourrielReponse, EnregistrerCourrielRequete> gestionnaireEnregistrerCourriel,
    IGestionnaireRequete<GererConnexionReponse, GererConnexionRequete> gestionnaireGererConnexion,
    IGestionnaireRequete<IReadOnlyList<ConnexionDto>, ListerConnexionsRequete> gestionnaireListerConnexions,
    IGestionnaireRequete<LierFournisseurReponse, LierFournisseurRequete> gestionnaireLierFournisseur,
    IGestionnaireRequete<ModifierNomAffichageReponse, ModifierNomAffichageRequete> gestionnaireModifierNomAffichage,
    IGestionnaireRequete<ModifierPhotoReponse, ModifierPhotoRequete> gestionnaireModifierPhoto,
    IGestionnaireRequete<ModifierVisibiliteReponse, ModifierVisibiliteRequete> gestionnaireModifierVisibilite,
    IGestionnaireRequete<PhotoDto?, ObtenirPhotoRequete> gestionnaireObtenirPhoto,
    IGestionnaireRequete<ProfilDto?, ObtenirProfilRequete> gestionnaireObtenirProfil,
    IGestionnaireRequete<RegenererCodeAmitieReponse, RegenererCodeAmitieRequete> gestionnaireRegenererCodeAmitie,
    IGestionnaireRequete<RetirerConnexionReponse, RetirerConnexionRequete> gestionnaireRetirerConnexion,
    IGestionnaireRequete<RetirerPhotoReponse, RetirerPhotoRequete> gestionnaireRetirerPhoto,
    IGestionnaireRequete<SupprimerCompteReponse, SupprimerCompteRequete> gestionnaireSupprimerCompte,
    IGestionnaireRequete<StatutVerificationConnexion, VerifierConnexionRequete> gestionnaireVerifierConnexion)
    : IDomaineCompte
{
    private readonly IGestionnaireRequete<ConfirmerCourrielReponse, ConfirmerCourrielRequete> _gestionnaireConfirmerCourriel = gestionnaireConfirmerCourriel;

    private readonly IGestionnaireRequete<DemanderVerificationCourrielReponse, DemanderVerificationCourrielRequete> _gestionnaireDemanderVerificationCourriel = gestionnaireDemanderVerificationCourriel;

    private readonly IGestionnaireRequete<EnregistrerCourrielReponse, EnregistrerCourrielRequete> _gestionnaireEnregistrerCourriel = gestionnaireEnregistrerCourriel;

    private readonly IGestionnaireRequete<GererConnexionReponse, GererConnexionRequete> _gestionnaireGererConnexion = gestionnaireGererConnexion;

    private readonly IGestionnaireRequete<IReadOnlyList<ConnexionDto>, ListerConnexionsRequete> _gestionnaireListerConnexions = gestionnaireListerConnexions;

    private readonly IGestionnaireRequete<LierFournisseurReponse, LierFournisseurRequete> _gestionnaireLierFournisseur = gestionnaireLierFournisseur;

    private readonly IGestionnaireRequete<ModifierNomAffichageReponse, ModifierNomAffichageRequete> _gestionnaireModifierNomAffichage = gestionnaireModifierNomAffichage;

    private readonly IGestionnaireRequete<ModifierVisibiliteReponse, ModifierVisibiliteRequete> _gestionnaireModifierVisibilite = gestionnaireModifierVisibilite;

    private readonly IGestionnaireRequete<ProfilDto?, ObtenirProfilRequete> _gestionnaireObtenirProfil = gestionnaireObtenirProfil;

    private readonly IGestionnaireRequete<RegenererCodeAmitieReponse, RegenererCodeAmitieRequete> _gestionnaireRegenererCodeAmitie = gestionnaireRegenererCodeAmitie;

    private readonly IGestionnaireRequete<SupprimerCompteReponse, SupprimerCompteRequete> _gestionnaireSupprimerCompte = gestionnaireSupprimerCompte;

    private readonly IGestionnaireRequete<ModifierPhotoReponse, ModifierPhotoRequete> _gestionnaireModifierPhoto = gestionnaireModifierPhoto;

    private readonly IGestionnaireRequete<PhotoDto?, ObtenirPhotoRequete> _gestionnaireObtenirPhoto = gestionnaireObtenirPhoto;

    private readonly IGestionnaireRequete<RetirerConnexionReponse, RetirerConnexionRequete> _gestionnaireRetirerConnexion = gestionnaireRetirerConnexion;

    private readonly IGestionnaireRequete<RetirerPhotoReponse, RetirerPhotoRequete> _gestionnaireRetirerPhoto = gestionnaireRetirerPhoto;

    private readonly IGestionnaireRequete<StatutVerificationConnexion, VerifierConnexionRequete> _gestionnaireVerifierConnexion = gestionnaireVerifierConnexion;

    public Task<ModifierPhotoReponse> ModifierPhotoAsync(ModifierPhotoRequete requete)
    {
        return _gestionnaireModifierPhoto.TraiterAsync(requete);
    }

    public Task<PhotoDto?> ObtenirPhotoAsync(ObtenirPhotoRequete requete)
    {
        return _gestionnaireObtenirPhoto.TraiterAsync(requete);
    }

    public Task<RetirerPhotoReponse> RetirerPhotoAsync(RetirerPhotoRequete requete)
    {
        return _gestionnaireRetirerPhoto.TraiterAsync(requete);
    }

    public Task<ConfirmerCourrielReponse> ConfirmerCourrielAsync(ConfirmerCourrielRequete requete)
    {
        return _gestionnaireConfirmerCourriel.TraiterAsync(requete);
    }

    public Task<DemanderVerificationCourrielReponse> DemanderVerificationCourrielAsync(DemanderVerificationCourrielRequete requete)
    {
        return _gestionnaireDemanderVerificationCourriel.TraiterAsync(requete);
    }

    public Task<EnregistrerCourrielReponse> EnregistrerCourrielAsync(EnregistrerCourrielRequete requete)
    {
        return _gestionnaireEnregistrerCourriel.TraiterAsync(requete);
    }

    public Task<GererConnexionReponse> GererConnexionAsync(GererConnexionRequete requete)
    {
        return _gestionnaireGererConnexion.TraiterAsync(requete);
    }

    public Task<LierFournisseurReponse> LierFournisseurAsync(LierFournisseurRequete requete)
    {
        return _gestionnaireLierFournisseur.TraiterAsync(requete);
    }

    public Task<IReadOnlyList<ConnexionDto>> ListerConnexionsAsync(ListerConnexionsRequete requete)
    {
        return _gestionnaireListerConnexions.TraiterAsync(requete);
    }

    public Task<ModifierNomAffichageReponse> ModifierNomAffichageAsync(ModifierNomAffichageRequete requete)
    {
        return _gestionnaireModifierNomAffichage.TraiterAsync(requete);
    }

    public Task<ModifierVisibiliteReponse> ModifierVisibiliteAsync(ModifierVisibiliteRequete requete)
    {
        return _gestionnaireModifierVisibilite.TraiterAsync(requete);
    }

    public Task<ProfilDto?> ObtenirProfilAsync(ObtenirProfilRequete requete)
    {
        return _gestionnaireObtenirProfil.TraiterAsync(requete);
    }

    public Task<RegenererCodeAmitieReponse> RegenererCodeAmitieAsync(RegenererCodeAmitieRequete requete)
    {
        return _gestionnaireRegenererCodeAmitie.TraiterAsync(requete);
    }

    public Task<RetirerConnexionReponse> RetirerConnexionAsync(RetirerConnexionRequete requete)
    {
        return _gestionnaireRetirerConnexion.TraiterAsync(requete);
    }

    public Task<SupprimerCompteReponse> SupprimerCompteAsync(SupprimerCompteRequete requete)
    {
        return _gestionnaireSupprimerCompte.TraiterAsync(requete);
    }

    public Task<StatutVerificationConnexion> VerifierConnexionAsync(VerifierConnexionRequete requete)
    {
        return _gestionnaireVerifierConnexion.TraiterAsync(requete);
    }
}
