using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Courriel;

/// <summary>
/// En développement, sans clé du service d'envoi : aucun courriel ne part, la version texte est écrite dans le journal
/// de l'application. Le destinataire n'y est pas inscrit.
/// </summary>
public class EnvoiCourrielJournal : IEnvoiCourriel
{
    private readonly ILogger<EnvoiCourrielJournal> _journal;

    public EnvoiCourrielJournal(ILogger<EnvoiCourrielJournal> journal)
    {
        _journal = journal;
    }

    public Task<bool> EnvoyerAsync(MessageCourriel message)
    {
        ArgumentNullException.ThrowIfNull(message);

        _journal.LogInformation("Courriel non envoyé « {Sujet} » :\n{Texte}", message.Sujet, message.Texte);

        return Task.FromResult(true);
    }
}
