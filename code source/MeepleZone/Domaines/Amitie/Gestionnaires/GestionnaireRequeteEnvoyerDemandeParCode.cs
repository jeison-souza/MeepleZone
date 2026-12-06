using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public partial class GestionnaireRequeteEnvoyerDemandeParCode(
    IDepotAmitie depotAmitie,
    IEnvoiDemande envoiDemande,
    IUtilisateurCourant utilisateurCourant,
    TimeProvider timeProvider)
    : IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCodeRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IEnvoiDemande _envoiDemande = envoiDemande;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<EnvoyerDemandeReponse> TraiterAsync(EnvoyerDemandeParCodeRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        // Le trait d'union de l'affichage est ignoré et les lettres sont mises en majuscules.
        var code = (requete.Code ?? string.Empty).Trim().Replace("-", string.Empty).ToUpperInvariant();
        if (!FormatCode().IsMatch(code))
        {
            return new EnvoyerDemandeReponse(StatutEnvoiDemande.SaisieInvalide);
        }

        var demandeur = await _depotAmitie.TrouverUtilisateurAsync(_utilisateurCourant.Id)
            ?? throw new InvalidOperationException("La personne connectée n'a plus de compte.");
        if (demandeur.CodeAmitie == code)
        {
            return new EnvoyerDemandeReponse(StatutEnvoiDemande.DemandeASoiMeme);
        }

        // Les comptes techniques n'ont pas d'amis.
        var destinataire = await _depotAmitie.TrouverUtilisateurParCodeAsync(code);
        if (destinataire == null || destinataire.Role == Roles.Systeme)
        {
            return new EnvoyerDemandeReponse(StatutEnvoiDemande.CodeIntrouvable);
        }

        var demande = new DemandeAmitie
        {
            Id = Guid.CreateVersion7(_timeProvider.GetUtcNow()),
            DemandeurId = demandeur.Id,
            DestinataireId = destinataire.Id,
            CodeDestinataire = code,
        };

        // Seul un courriel vérifié reçoit un avis.
        var avis = destinataire.Courriel != null && destinataire.CourrielVerifieLe != null
            ? new CourrielDemande(destinataire.Courriel, demandeur.NomAffichage, invitation: false)
            : null;

        return new EnvoyerDemandeReponse(await _envoiDemande.EnvoyerAsync(demande, avis));
    }

    [GeneratedRegex(@"^[A-HJ-NP-Z2-9]{8}\z")]
    private static partial Regex FormatCode();
}
