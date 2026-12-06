using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Entites;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Domaines.Amitie;

public class AvisDemande(
    IDepotAmitie depotAmitie,
    ParametresAmitie parametres,
    TimeProvider timeProvider,
    IRedacteurCourrielAmitie redacteur,
    ILiensAmitie liens,
    IEnvoiCourriel envoiCourriel) : IAvisDemande
{
    private readonly IDepotAmitie _depotAmitie = depotAmitie;

    private readonly ParametresAmitie _parametres = parametres;

    private readonly TimeProvider _timeProvider = timeProvider;

    private readonly IRedacteurCourrielAmitie _redacteur = redacteur;

    private readonly ILiensAmitie _liens = liens;

    private readonly IEnvoiCourriel _envoiCourriel = envoiCourriel;

    public async Task EnvoyerAsync(DemandeAmitie demande, CourrielDemande courriel)
    {
        ArgumentNullException.ThrowIfNull(demande);
        ArgumentNullException.ThrowIfNull(courriel);

        // Les deux comptes comprennent la demande qui vient d'être créée.
        var depuis = _timeProvider.GetUtcNow() - TimeSpan.FromHours(24);
        if (await _depotAmitie.CompterDemandesDepuisAsync(demande.DemandeurId, depuis) > _parametres.LimiteDemandesParJour)
        {
            return;
        }

        if (await _depotAmitie.CompterDemandesVersDepuisAsync(demande.DestinataireId, courriel.Adresse, depuis)
            > _parametres.LimiteCourrielsParAdresse)
        {
            return;
        }

        var message = courriel.Invitation
            ? _redacteur.RedigerInvitation(courriel.Adresse, courriel.NomDemandeur, _liens.Profil())
            : _redacteur.RedigerAvis(courriel.Adresse, courriel.NomDemandeur, _liens.Amis());

        await _envoiCourriel.EnvoyerAsync(message);
    }
}
