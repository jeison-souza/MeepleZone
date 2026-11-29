using MeepleZone.Systeme.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace MeepleZone.Site.Courriels;

/// <summary>
/// Envoi réel par l'API HTTPS de Resend (ADR 0018). Le client HTTP arrive avec son adresse de base et sa clé.
/// Ni l'adresse du destinataire ni le lien ne sont inscrits dans le journal.
/// </summary>
public class EnvoiCourrielVerificationResend : IEnvoiCourrielVerification
{
    private const string Sujet = "Vérification de votre courriel MeepleZone";

    private readonly HttpClient _client;
    private readonly LienVerificationCourriel _lien;
    private readonly ParametresEnvoiCourriel _parametres;
    private readonly ILogger<EnvoiCourrielVerificationResend> _journal;

    public EnvoiCourrielVerificationResend(
        HttpClient client,
        LienVerificationCourriel lien,
        ParametresEnvoiCourriel parametres,
        ILogger<EnvoiCourrielVerificationResend> journal)
    {
        _client = client;
        _lien = lien;
        _parametres = parametres;
        _journal = journal;
    }

    public async Task<bool> EnvoyerAsync(string courriel, Guid demandeId, TimeSpan dureeValidite)
    {
        var message = new
        {
            from = _parametres.Expediteur,
            to = new[] { courriel },
            subject = Sujet,
            text = RedigerTexte(_lien.Construire(_parametres.AdresseSite, demandeId), dureeValidite),
        };

        try
        {
            using var reponse = await _client.PostAsJsonAsync("emails", message);
            if (reponse.IsSuccessStatusCode)
            {
                return true;
            }

            // Le corps de la réponse n'est pas journalisé : il peut reprendre l'adresse.
            _journal.LogError("Le service d'envoi a refusé un courriel de vérification, statut {Statut}.", (int)reponse.StatusCode);
        }
        catch (Exception erreur) when (erreur is HttpRequestException or TaskCanceledException)
        {
            // TaskCanceledException : le délai d'attente du client est dépassé.
            _journal.LogError(erreur, "Le service d'envoi de courriels n'a pas répondu.");
        }

        return false;
    }

    private static string RedigerTexte(string lien, TimeSpan dureeValidite)
    {
        return string.Join(
            '\n',
            "Bonjour,",
            "",
            "Pour vérifier ce courriel dans MeepleZone, ouvrez ce lien pendant que vous êtes connecté à votre compte :",
            "",
            lien,
            "",
            $"Ce lien est valide pendant {DecrireDuree(dureeValidite)}.",
            "Si vous n'avez rien demandé, ignorez ce message.",
            "",
            "MeepleZone");
    }

    private static string DecrireDuree(TimeSpan duree)
    {
        // Une durée de moins d'une minute est annoncée comme une minute, jamais comme zéro.
        var minutes = Math.Max(1, (int)duree.TotalMinutes);
        var (nombre, unite) = minutes % 60 == 0 ? (minutes / 60, "heure") : (minutes, "minute");

        return nombre > 1 ? $"{nombre} {unite}s" : $"{nombre} {unite}";
    }
}
