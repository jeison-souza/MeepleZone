using MeepleZone.Domaines.Compte.Contrats.Constantes;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Globalization;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Compte.Gestionnaires;

public class GestionnaireRequeteModifierNomAffichage(IDepotCompte depotCompte, IUtilisateurCourant utilisateurCourant)
    : IGestionnaireRequete<ModifierNomAffichageReponse, ModifierNomAffichageRequete>
{
    private readonly IDepotCompte _depotCompte = depotCompte;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    public async Task<ModifierNomAffichageReponse> TraiterAsync(ModifierNomAffichageRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var nom = requete.NomAffichage?.Trim();
        if (string.IsNullOrEmpty(nom) || new StringInfo(nom).LengthInTextElements > LimitesNomAffichage.LongueurMaximale)
        {
            return Refus(StatutModificationNomAffichage.NomInvalide);
        }

        var resultat = await _depotCompte.ModifierNomAffichageAsync(_utilisateurCourant.Id, nom);

        return resultat switch
        {
            ResultatModificationNomAffichage.Modifie => new ModifierNomAffichageReponse(StatutModificationNomAffichage.Modifie, nom),
            ResultatModificationNomAffichage.Introuvable => Refus(StatutModificationNomAffichage.CompteIntrouvable),
            ResultatModificationNomAffichage.CompteProtege => Refus(StatutModificationNomAffichage.CompteProtege),
            _ => throw new InvalidOperationException($"Résultat de modification inattendu : {resultat}."),
        };
    }

    private static ModifierNomAffichageReponse Refus(StatutModificationNomAffichage statut)
    {
        return new ModifierNomAffichageReponse(statut, null);
    }
}
