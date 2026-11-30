using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Courriel;

/// <summary>
/// Envoi réel par l'API HTTPS de Resend (ADR 0018). Le client HTTP arrive avec son adresse de base et sa clé.
/// Ni le destinataire ni le contenu du message ne sont inscrits dans le journal.
/// </summary>
public class EnvoiCourrielResend : IEnvoiCourriel
{
    private readonly HttpClient _client;
    private readonly ParametresResend _parametres;
    private readonly ILogger<EnvoiCourrielResend> _journal;

    public EnvoiCourrielResend(HttpClient client, ParametresResend parametres, ILogger<EnvoiCourrielResend> journal)
    {
        _client = client;
        _parametres = parametres;
        _journal = journal;
    }

    public async Task<bool> EnvoyerAsync(MessageCourriel message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var corps = new Corps(
            _parametres.Expediteur,
            [message.Destinataire],
            message.Sujet,
            message.Texte,
            message.Html,
            message.Images.Count == 0
                ? null
                : [.. message.Images.Select(image => new PieceJointe(image.Contenu, image.NomFichier, image.Identifiant, image.TypeContenu))]);

        try
        {
            using var reponse = await _client.PostAsJsonAsync("emails", corps);
            if (reponse.IsSuccessStatusCode)
            {
                return true;
            }

            // Le corps de la réponse n'est pas journalisé : il peut reprendre l'adresse.
            _journal.LogError("Le service d'envoi a refusé un courriel, statut {Statut}.", (int)reponse.StatusCode);
        }
        catch (Exception erreur) when (erreur is HttpRequestException or TaskCanceledException)
        {
            // TaskCanceledException : le délai d'attente du client est dépassé.
            _journal.LogError(erreur, "Le service d'envoi de courriels n'a pas répondu.");
        }

        return false;
    }

    // Noms attendus par l'API de Resend.
    private sealed record Corps(
        [property: JsonPropertyName("from")] string Expediteur,
        [property: JsonPropertyName("to")] string[] Destinataires,
        [property: JsonPropertyName("subject")] string Sujet,
        [property: JsonPropertyName("text")] string Texte,
        [property: JsonPropertyName("html")] string Html,
        [property: JsonPropertyName("attachments"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PieceJointe[]? PiecesJointes);

    // Le contenu, en octets, est écrit en base 64.
    private sealed record PieceJointe(
        [property: JsonPropertyName("content")] byte[] Contenu,
        [property: JsonPropertyName("filename")] string NomFichier,
        [property: JsonPropertyName("content_id")] string Identifiant,
        [property: JsonPropertyName("content_type")] string TypeContenu);
}
