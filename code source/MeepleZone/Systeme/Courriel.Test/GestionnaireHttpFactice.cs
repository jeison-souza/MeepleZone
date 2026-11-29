using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace MeepleZone.Systeme.Courriel.Test;

/// <summary>Remplace le réseau : garde la dernière requête et rend la réponse ou l'erreur demandée.</summary>
internal sealed class GestionnaireHttpFactice : HttpMessageHandler
{
    private readonly HttpStatusCode _statut;
    private readonly Exception? _erreur;

    public GestionnaireHttpFactice(HttpStatusCode statut = HttpStatusCode.OK, Exception? erreur = null)
    {
        _statut = statut;
        _erreur = erreur;
    }

    public HttpMethod? Methode { get; private set; }

    public Uri? Adresse { get; private set; }

    public string? Autorisation { get; private set; }

    public string? Agent { get; private set; }

    public string? Corps { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Methode = request.Method;
        Adresse = request.RequestUri;
        Autorisation = request.Headers.Authorization?.ToString();
        Agent = request.Headers.UserAgent.ToString();
        Corps = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

        if (_erreur is not null)
        {
            throw _erreur;
        }

        // Le corps d'un refus peut reprendre l'adresse : il ne doit pas se retrouver dans le journal.
        return new HttpResponseMessage(_statut) { Content = new StringContent("personne@exemple.invalid") };
    }
}
