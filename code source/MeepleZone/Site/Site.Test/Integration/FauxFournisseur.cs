using Microsoft.AspNetCore.Authentication.OAuth;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace MeepleZone.Site.Test.Integration;

/// <summary>
/// Les réponses d'un fournisseur d'identité, sans réseau : un jeton, puis le compte au format JSON. Toute autre adresse
/// fait échouer le test.
/// </summary>
public sealed class FauxFournisseur(OAuthOptions options, Func<string> compte) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var adresse = request.RequestUri!.GetLeftPart(UriPartial.Path);

        if (adresse == options.TokenEndpoint)
        {
            return Repondre("""{"access_token":"faux-jeton","token_type":"Bearer","expires_in":3600}""");
        }

        if (adresse == options.UserInformationEndpoint)
        {
            return Repondre(compte());
        }

        throw new InvalidOperationException($"Adresse inattendue : {request.RequestUri}.");
    }

    private static Task<HttpResponseMessage> Repondre(string json)
    {
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
    }
}
