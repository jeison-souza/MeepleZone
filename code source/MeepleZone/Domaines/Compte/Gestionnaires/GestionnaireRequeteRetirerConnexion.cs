using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte.Gestionnaires;

public class GestionnaireRequeteRetirerConnexion(IDepotCompte depotCompte, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<RetirerConnexionReponse, RetirerConnexionRequete>
{
    private readonly IDepotCompte _depotCompte = depotCompte;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<RetirerConnexionReponse> TraiterAsync(RetirerConnexionRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        // Le dépôt ne retire qu'une connexion du compte courant et jamais la dernière.
        var resultat = await _depotCompte.RetirerIdentiteAsync(_utilisateurCourant.Id, requete.ConnexionId);

        return resultat switch
        {
            ResultatRetraitIdentite.Retiree => new RetirerConnexionReponse(StatutRetraitConnexion.Retiree),
            ResultatRetraitIdentite.Introuvable => new RetirerConnexionReponse(StatutRetraitConnexion.ConnexionIntrouvable),
            ResultatRetraitIdentite.DerniereIdentite => new RetirerConnexionReponse(StatutRetraitConnexion.DerniereConnexion),
            ResultatRetraitIdentite.Conflit => new RetirerConnexionReponse(StatutRetraitConnexion.Conflit),
            _ => throw new InvalidOperationException($"Résultat de retrait inattendu : {resultat}."),
        };
    }
}
