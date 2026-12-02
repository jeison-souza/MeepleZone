using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte;

public interface IDomaineCompte
{
    Task<ConfirmerCourrielReponse> ConfirmerCourrielAsync(ConfirmerCourrielRequete requete);

    Task<DemanderVerificationCourrielReponse> DemanderVerificationCourrielAsync(DemanderVerificationCourrielRequete requete);

    Task<EnregistrerCourrielReponse> EnregistrerCourrielAsync(EnregistrerCourrielRequete requete);

    Task<GererConnexionReponse> GererConnexionAsync(GererConnexionRequete requete);

    Task<LierFournisseurReponse> LierFournisseurAsync(LierFournisseurRequete requete);

    Task<IReadOnlyList<ConnexionDto>> ListerConnexionsAsync(ListerConnexionsRequete requete);

    Task<ModifierNomAffichageReponse> ModifierNomAffichageAsync(ModifierNomAffichageRequete requete);

    Task<ModifierPhotoReponse> ModifierPhotoAsync(ModifierPhotoRequete requete);

    Task<ModifierVisibiliteReponse> ModifierVisibiliteAsync(ModifierVisibiliteRequete requete);

    Task<PhotoDto?> ObtenirPhotoAsync(ObtenirPhotoRequete requete);

    Task<ProfilDto?> ObtenirProfilAsync(ObtenirProfilRequete requete);

    Task<RegenererCodeAmitieReponse> RegenererCodeAmitieAsync(RegenererCodeAmitieRequete requete);

    Task<RetirerPhotoReponse> RetirerPhotoAsync(RetirerPhotoRequete requete);

    Task<RetirerConnexionReponse> RetirerConnexionAsync(RetirerConnexionRequete requete);

    Task<SupprimerCompteReponse> SupprimerCompteAsync(SupprimerCompteRequete requete);

    Task<StatutVerificationConnexion> VerifierConnexionAsync(VerifierConnexionRequete requete);
}
