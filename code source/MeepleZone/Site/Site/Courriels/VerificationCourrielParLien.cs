using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using System.Threading.Tasks;

namespace MeepleZone.Site.Courriels;

/// <summary>
/// Confirmation d'un courriel à partir de la valeur reçue dans le lien, pour la page de vérification. La page exige une
/// session : le domaine n'accepte la demande que pour le compte connecté.
/// </summary>
public class VerificationCourrielParLien
{
    private readonly LienVerificationCourriel _lien;
    private readonly IDomaineCompte _domaine;

    public VerificationCourrielParLien(LienVerificationCourriel lien, IDomaineCompte domaine)
    {
        _lien = lien;
        _domaine = domaine;
    }

    public async Task<StatutConfirmationCourriel> ConfirmerAsync(string? valeur)
    {
        if (_lien.Lire(valeur) is not { } demandeId)
        {
            return StatutConfirmationCourriel.LienInvalide;
        }

        var reponse = await _domaine.ConfirmerCourrielAsync(new ConfirmerCourrielRequete(demandeId));

        return reponse.Statut;
    }
}
