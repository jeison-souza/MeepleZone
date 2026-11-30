using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte.Gestionnaires;

public class GestionnaireRequeteDemanderVerificationCourriel(
    IDepotCompte depotCompte,
    IDepotVerification depotVerification,
    ILienVerificationCourriel lienVerification,
    IRedacteurCourrielVerification redacteurCourriel,
    IEnvoiCourriel envoiCourriel,
    IUtilisateurCourant utilisateurCourant,
    ParametresVerificationCourriel parametres,
    TimeProvider timeProvider)
    : IGestionnaireRequete<DemanderVerificationCourrielReponse, DemanderVerificationCourrielRequete>
{
    private readonly IDepotCompte _depotCompte = depotCompte;

    private readonly IDepotVerification _depotVerification = depotVerification;

    private readonly ILienVerificationCourriel _lienVerification = lienVerification;

    private readonly IRedacteurCourrielVerification _redacteurCourriel = redacteurCourriel;

    private readonly IEnvoiCourriel _envoiCourriel = envoiCourriel;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    private readonly ParametresVerificationCourriel _parametres = parametres;

    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<DemanderVerificationCourrielReponse> TraiterAsync(DemanderVerificationCourrielRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var utilisateur = await _depotCompte.TrouverUtilisateurAsync(_utilisateurCourant.Id);
        if (utilisateur == null)
        {
            return Reponse(StatutDemandeVerification.CompteIntrouvable);
        }

        if (utilisateur.Courriel == null)
        {
            return Reponse(StatutDemandeVerification.AucunCourriel);
        }

        if (utilisateur.CourrielVerifieLe != null)
        {
            return Reponse(StatutDemandeVerification.DejaVerifie);
        }

        // Le premier compte qui vérifie un courriel l'obtient (ADR 0017) : inutile d'écrire à une adresse déjà prise.
        if (await _depotCompte.VerifierPresenceCourrielAsync(utilisateur.Courriel) == PresenceCourriel.Verifiee)
        {
            return Reponse(StatutDemandeVerification.CourrielDejaUtilise);
        }

        var maintenant = _timeProvider.GetUtcNow();
        var debutFenetre = maintenant - ParametresVerificationCourriel.Fenetre;
        var activite = await _depotVerification.ObtenirActiviteAsync(utilisateur.Id, utilisateur.Courriel, debutFenetre);

        if (activite.DerniereDemandeDuCompte is { } derniere && maintenant - derniere < _parametres.IntervalleMinimal)
        {
            return Reponse(StatutDemandeVerification.TropTot);
        }

        if (activite.NombreDuCompte >= _parametres.MaximumParCompte || activite.NombreVersAdresse >= _parametres.MaximumParAdresse)
        {
            return Reponse(StatutDemandeVerification.LimiteAtteinte);
        }

        var demande = new DemandeVerification
        {
            Id = Guid.CreateVersion7(maintenant),
            UtilisateurId = utilisateur.Id,
            Courriel = utilisateur.Courriel,
            DureeValidite = _parametres.DureeValidite,
        };

        var creation = await _depotVerification.CreerDemandeAsync(demande, debutFenetre, maintenant);
        if (creation == ResultatCreationDemandeVerification.CompteIntrouvable)
        {
            return Reponse(StatutDemandeVerification.CompteIntrouvable);
        }

        // La demande est enregistrée avant l'envoi : un envoi qui échoue compte aussi dans les limites.
        var message = _redacteurCourriel.Rediger(demande.Courriel, _lienVerification.Construire(demande.Id), demande.DureeValidite);
        if (!await _envoiCourriel.EnvoyerAsync(message))
        {
            return Reponse(StatutDemandeVerification.EnvoiImpossible);
        }

        await _depotVerification.MarquerEnvoyeeAsync(demande.Id, _timeProvider.GetUtcNow());

        return Reponse(StatutDemandeVerification.Envoyee);
    }

    private static DemanderVerificationCourrielReponse Reponse(StatutDemandeVerification statut)
    {
        return new DemanderVerificationCourrielReponse(statut);
    }
}
