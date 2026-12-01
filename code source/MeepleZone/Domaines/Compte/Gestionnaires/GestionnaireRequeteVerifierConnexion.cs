using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System.Linq;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte.Gestionnaires;

public class GestionnaireRequeteVerifierConnexion(IDepotCompte depotCompte, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<StatutVerificationConnexion, VerifierConnexionRequete>
{
    private readonly IDepotCompte _depotCompte = depotCompte;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<StatutVerificationConnexion> TraiterAsync(VerifierConnexionRequete requete)
    {
        // Seules les connexions de la personne connectée sont examinées.
        var identites = await _depotCompte.ListerIdentitesAsync(_utilisateurCourant.Id);
        var identite = identites.FirstOrDefault(i => i.Id == requete.ConnexionId);
        if (identite == null)
        {
            return StatutVerificationConnexion.ConnexionIntrouvable;
        }

        if (identite.Fournisseur != requete.Fournisseur || identite.IdentifiantCompteExterne != requete.IdentifiantCompteExterne)
        {
            return StatutVerificationConnexion.AutreCompte;
        }

        return StatutVerificationConnexion.Correspond;
    }
}
