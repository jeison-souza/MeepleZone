using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public class GestionnaireRequeteIgnorerDemande(IDepotAmitie depotAmitie, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<TraiterDemandeReponse, IgnorerDemandeRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<TraiterDemandeReponse> TraiterAsync(IgnorerDemandeRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var resultat = await _depotAmitie.ModifierStatutDemandeAsync(requete.DemandeId, _utilisateurCourant.Id, StatutsDemandeAmitie.Ignoree);

        return resultat switch
        {
            ResultatModificationDemande.Modifiee => new TraiterDemandeReponse(StatutTraitementDemande.Traitee),
            ResultatModificationDemande.Introuvable => new TraiterDemandeReponse(StatutTraitementDemande.DemandeIntrouvable),
            _ => throw new InvalidOperationException($"Résultat de modification inattendu : {resultat}."),
        };
    }
}
