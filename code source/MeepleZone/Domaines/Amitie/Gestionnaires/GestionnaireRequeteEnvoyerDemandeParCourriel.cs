using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Entites;
using MeepleZone.Systeme.Entites.Constantes;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using MeepleZone.Systeme.Noyau;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie.Gestionnaires;

public class GestionnaireRequeteEnvoyerDemandeParCourriel(
    IDepotAmitie depotAmitie,
    IEnvoiDemande envoiDemande,
    IUtilisateurCourant utilisateurCourant,
    TimeProvider timeProvider)
    : IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCourrielRequete>
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly IEnvoiDemande _envoiDemande = envoiDemande;

    private readonly IUtilisateurCourant _utilisateurCourant = utilisateurCourant;

    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<EnvoyerDemandeReponse> TraiterAsync(EnvoyerDemandeParCourrielRequete requete)
    {
        ArgumentNullException.ThrowIfNull(requete);

        var courriel = ValidationCourriel.Normaliser(requete.Courriel);
        if (!ValidationCourriel.EstUnCourriel(courriel))
        {
            return new EnvoyerDemandeReponse(StatutEnvoiDemande.SaisieInvalide);
        }

        var demandeur = await _depotAmitie.TrouverUtilisateurAsync(_utilisateurCourant.Id)
            ?? throw new InvalidOperationException("La personne connectée n'a plus de compte.");
        if (string.Equals(demandeur.Courriel, courriel, StringComparison.OrdinalIgnoreCase))
        {
            return new EnvoyerDemandeReponse(StatutEnvoiDemande.DemandeASoiMeme);
        }

        // Seul un courriel vérifié établit la personne visée. Un compte technique n'est jamais rattaché.
        var destinataire = await _depotAmitie.TrouverUtilisateurParCourrielVerifieAsync(courriel);
        var destinataireId = destinataire?.Role == Roles.Systeme ? null : destinataire?.Id;

        var demande = new DemandeAmitie
        {
            Id = Guid.CreateVersion7(_timeProvider.GetUtcNow()),
            DemandeurId = demandeur.Id,
            DestinataireId = destinataireId,
            CourrielDestinataire = courriel,
        };

        // Avis à la personne qui a vérifié ce courriel; sinon, invitation sur demande. Un compte technique n'a ni l'un
        // ni l'autre.
        CourrielDemande? aEnvoyer = null;
        if (destinataireId != null)
        {
            aEnvoyer = new CourrielDemande(courriel, demandeur.NomAffichage, invitation: false);
        }
        else if (destinataire == null && requete.Inviter)
        {
            aEnvoyer = new CourrielDemande(courriel, demandeur.NomAffichage, invitation: true);
        }

        return new EnvoyerDemandeReponse(await _envoiDemande.EnvoyerAsync(demande, aEnvoyer));
    }
}
