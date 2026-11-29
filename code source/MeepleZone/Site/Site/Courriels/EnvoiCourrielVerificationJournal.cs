using MeepleZone.Systeme.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Site.Courriels;

/// <summary>
/// En développement, sans clé du service d'envoi : aucun courriel ne part, le lien est écrit dans le journal de l'application.
/// L'adresse de courriel n'y est pas inscrite.
/// </summary>
public class EnvoiCourrielVerificationJournal : IEnvoiCourrielVerification
{
    private readonly LienVerificationCourriel _lien;
    private readonly Uri _adresseSite;
    private readonly ILogger<EnvoiCourrielVerificationJournal> _journal;

    public EnvoiCourrielVerificationJournal(LienVerificationCourriel lien, Uri adresseSite, ILogger<EnvoiCourrielVerificationJournal> journal)
    {
        _lien = lien;
        _adresseSite = adresseSite;
        _journal = journal;
    }

    public Task<bool> EnvoyerAsync(string courriel, Guid demandeId, TimeSpan dureeValidite)
    {
        _journal.LogInformation(
            "Lien de vérification du courriel, valide {DureeValidite} : {Lien}",
            dureeValidite,
            _lien.Construire(_adresseSite, demandeId));

        return Task.FromResult(true);
    }
}
