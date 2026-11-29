using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte.Gestionnaires;

public class GestionnaireRequeteConfirmerCourriel(
    IDepotCompte depotCompte,
    IDepotVerification depotVerification,
    IUtilisateurCourant utilisateurCourant,
    TimeProvider timeProvider)
    : IGestionnaireRequete<ConfirmerCourrielReponse, ConfirmerCourrielRequete>
{
    private readonly IDepotCompte _depotCompte = depotCompte;

    private readonly IDepotVerification _depotVerification = depotVerification;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<ConfirmerCourrielReponse> TraiterAsync(ConfirmerCourrielRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var utilisateur = await _depotCompte.TrouverUtilisateurAsync(_utilisateurCourant.Id);
        if (utilisateur == null)
        {
            return Reponse(StatutConfirmationCourriel.CompteIntrouvable);
        }

        // Recevoir le courriel ne suffit pas : la demande doit être celle de la personne connectée (ADR 0017).
        var demande = await _depotVerification.TrouverDemandeAsync(requete.DemandeId);
        if (demande == null
            || demande.UtilisateurId != utilisateur.Id
            || !string.Equals(demande.Courriel, utilisateur.Courriel, StringComparison.OrdinalIgnoreCase))
        {
            return Reponse(StatutConfirmationCourriel.LienInvalide);
        }

        // Un second clic sur le lien, même après son échéance, retrouve un courriel vérifié.
        if (utilisateur.CourrielVerifieLe != null)
        {
            return Reponse(StatutConfirmationCourriel.Verifie);
        }

        var maintenant = _timeProvider.GetUtcNow();
        if (maintenant >= demande.CreeLe + demande.DureeValidite)
        {
            return Reponse(StatutConfirmationCourriel.LienExpire);
        }

        if (await _depotCompte.VerifierPresenceCourrielAsync(demande.Courriel) == PresenceCourriel.Verifiee)
        {
            return Reponse(StatutConfirmationCourriel.CourrielDejaUtilise);
        }

        var resultat = await _depotVerification.ConfirmerCourrielAsync(utilisateur.Id, demande.Courriel, maintenant, RattachementDemandes.Decider);

        return resultat switch
        {
            ResultatConfirmationCourriel.Verifie => Reponse(StatutConfirmationCourriel.Verifie),
            ResultatConfirmationCourriel.CourrielDejaUtilise => Reponse(StatutConfirmationCourriel.CourrielDejaUtilise),
            ResultatConfirmationCourriel.CourrielModifie => Reponse(StatutConfirmationCourriel.LienInvalide),
            ResultatConfirmationCourriel.CompteIntrouvable => Reponse(StatutConfirmationCourriel.CompteIntrouvable),
            _ => throw new InvalidOperationException($"Résultat de confirmation inattendu : {resultat}."),
        };
    }

    private static ConfirmerCourrielReponse Reponse(StatutConfirmationCourriel statut)
    {
        return new ConfirmerCourrielReponse(statut);
    }
}
