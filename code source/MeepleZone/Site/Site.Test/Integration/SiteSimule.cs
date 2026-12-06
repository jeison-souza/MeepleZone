using FakeItEasy;
using MeepleZone.Domaines.Amitie;
using MeepleZone.Domaines.Collection;
using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Integration;

/// <summary>
/// <see cref="SiteDeTest"/> avec de faux domaines (aucune base de données) et de faux fournisseurs d'identité, pour
/// suivre une connexion jusqu'au bout. Un par test : les faux gardent les appels reçus.
/// </summary>
public sealed class SiteSimule : IDisposable
{
    private readonly SiteDeTest _base = new();

    public SiteSimule()
    {
        Application = _base.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(Compte);
            services.AddSingleton(Collection);
            services.AddSingleton(Amitie);

            services.PostConfigure<GoogleOptions>(
                GoogleDefaults.AuthenticationScheme,
                options => options.Backchannel = new HttpClient(new FauxFournisseur(options, () => CompteGoogle)));
            services.PostConfigure<MicrosoftAccountOptions>(
                MicrosoftAccountDefaults.AuthenticationScheme,
                options => options.Backchannel = new HttpClient(new FauxFournisseur(options, () => CompteMicrosoft)));
        }));
        Client = Application.CreateClient(SiteDeTest.OptionsClient());
    }

    public IDomaineCompte Compte { get; } = A.Fake<IDomaineCompte>();

    public IDomaineCollection Collection { get; } = A.Fake<IDomaineCollection>();

    public IDomaineAmitie Amitie { get; } = A.Fake<IDomaineAmitie>();

    public WebApplicationFactory<Program> Application { get; }

    /// <summary>Un seul client : il garde les cookies, comme le navigateur de la personne.</summary>
    public HttpClient Client { get; }

    public string CompteGoogle { get; set; } = """{"sub":"google-123","name":"Camille Testeur","email":"camille@exemple.test"}""";

    public string CompteMicrosoft { get; set; } = """{"id":"microsoft-123","displayName":"Camille Testeur","mail":"camille@exemple.test"}""";

    public UtilisateurConnecteDto Utilisateur { get; } =
        new(Guid.CreateVersion7(), "Camille Testeur", "camille@exemple.test", "membre");

    /// <summary>Le domaine reconnaît la personne.</summary>
    public void AccepterLaConnexion()
    {
        A.CallTo(() => Compte.GererConnexionAsync(A<GererConnexionRequete>._))
            .Returns(new GererConnexionReponse(StatutConnexion.Connecte, Utilisateur));
    }

    /// <summary>
    /// Le parcours complet : départ vers le fournisseur, puis retour avec un code. Rend la réponse du retour.
    /// </summary>
    public async Task<HttpResponseMessage> SeConnecterAsync(string fournisseur, string requete)
    {
        var etat = await ConnexionExterneTests.DemarrerConnexion(Client, $"/connexion/{fournisseur}{requete}");

        return await Client.GetAsync(
            $"/signin-{fournisseur.ToLowerInvariant()}?code=faux-code&state={Uri.EscapeDataString(etat)}",
            TestContext.Current.CancellationToken);
    }

    public void Dispose()
    {
        Client.Dispose();
        Application.Dispose();
        _base.Dispose();
    }
}
