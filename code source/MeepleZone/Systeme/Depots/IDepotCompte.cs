using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Entites;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Depots;

public interface IDepotCompte
{
    Task<ResultatAjoutIdentite> AjouterIdentiteAsync(IdentiteExterne identite);

    Task<ResultatEnregistrementCompte> EnregistrerNouveauCompteAsync(Utilisateur utilisateur, IdentiteExterne identite);

    Task<IReadOnlyList<IdentiteExterne>> ListerIdentitesAsync(Guid utilisateurId);

    Task MettreAJourConnexionAsync(IdentiteExterne identite);

    Task<ResultatModificationCodeAmitie> ModifierCodeAmitieAsync(Guid utilisateurId, string code);

    /// <summary>
    /// Enregistre le courriel du compte et efface la date de sa vérification.
    /// </summary>
    Task<ResultatModificationCourriel> ModifierCourrielAsync(Guid utilisateurId, string courriel);

    /// <summary>
    /// Enregistre le nom d'affichage, déjà validé et sans espaces aux extrémités. Le compte technique « système »
    /// ne se renomme pas.
    /// </summary>
    Task<ResultatModificationNomAffichage> ModifierNomAffichageAsync(Guid utilisateurId, string nomAffichage);

    Task<ResultatModificationVisibilite> ModifierVisibiliteAsync(Guid utilisateurId, string visibilite);

    /// <summary>
    /// Retire une connexion externe du compte, à condition qu'elle lui appartienne et qu'elle ne soit pas la dernière.
    /// Une connexion inexistante ou d'un autre compte donne le même résultat.
    /// </summary>
    Task<ResultatRetraitIdentite> RetirerIdentiteAsync(Guid utilisateurId, Guid identiteId);

    Task<ResultatSuppressionCompte> SupprimerCompteAsync(Guid utilisateurId, Guid compteSupprimeId);

    Task<IdentiteExterne?> TrouverIdentiteAsync(string fournisseur, string identifiant);

    Task<Utilisateur?> TrouverUtilisateurAsync(Guid identifiant);

    Task<bool> VerifierExistenceCodeAmitieAsync(string code);

    Task<PresenceCourriel> VerifierPresenceCourrielAsync(string courriel);
}
