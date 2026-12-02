using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Site.Authentification.Actualisation;
using MeepleZone.Site.Authentification.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Authentification;

public class GestionActualisationIdentiteTests
{
    private readonly Guid _utilisateurId = Guid.NewGuid();

    private readonly IDomaineCompte _domaine = A.Fake<IDomaineCompte>();

    private readonly IAuthenticationService _authentification = A.Fake<IAuthenticationService>();

    [Fact]
    public async Task Traiter_AvecProfil_RefaitLeCookieAvecLeNomEtLeCourrielDeLaBase()
    {
        // Arrange
        A.CallTo(() => _domaine.ObtenirProfilAsync(A<ObtenirProfilRequete>._))
            .Returns(Profil("Nouveau nom", "nouveau@exemple.ca"));
        var http = CreerContexte(CreerUtilisateur("Ancien nom", "ancien@exemple.ca", "membre"));

        // Act
        var resultat = await GestionActualisationIdentite.Traiter(http, _domaine);

        // Assert
        A.CallTo(() => _authentification.SignInAsync(
                http,
                CookieAuthenticationDefaults.AuthenticationScheme,
                A<ClaimsPrincipal>.That.Matches(p =>
                    p.Id() == _utilisateurId
                    && p.NomAffichage() == "Nouveau nom"
                    && p.Courriel() == "nouveau@exemple.ca"
                    && p.IsInRole("membre")),
                A<AuthenticationProperties>._))
            .MustHaveHappenedOnceExactly();
        resultat.Should().BeOfType<RedirectHttpResult>().Which.Url.Should().Be(GestionActualisationIdentite.PageRetour);
    }

    [Fact]
    public async Task Traiter_ProfilSansCourriel_NePoseAucuneRevendicationDeCourriel()
    {
        // Arrange
        A.CallTo(() => _domaine.ObtenirProfilAsync(A<ObtenirProfilRequete>._)).Returns(Profil("Nom", null));
        var http = CreerContexte(CreerUtilisateur("Nom", "ancien@exemple.ca", "membre"));

        // Act
        await GestionActualisationIdentite.Traiter(http, _domaine);

        // Assert
        A.CallTo(() => _authentification.SignInAsync(
                http,
                A<string>._,
                A<ClaimsPrincipal>.That.Matches(p => p.Courriel() == null),
                A<AuthenticationProperties>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task Traiter_CompteIntrouvable_LaisseLeCookieTelQuel()
    {
        // Arrange
        A.CallTo(() => _domaine.ObtenirProfilAsync(A<ObtenirProfilRequete>._)).Returns((ProfilDto?)null);
        var http = CreerContexte(CreerUtilisateur("Nom", null, "membre"));

        // Act
        var resultat = await GestionActualisationIdentite.Traiter(http, _domaine);

        // Assert
        A.CallTo(_authentification).MustNotHaveHappened();
        resultat.Should().BeOfType<RedirectHttpResult>();
    }

    [Fact]
    public async Task Traiter_SansIdentifiantNiRole_NeTouchePasAuCookie()
    {
        // Arrange
        var http = CreerContexte(new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, "Nom")], "Google")));

        // Act
        var resultat = await GestionActualisationIdentite.Traiter(http, _domaine);

        // Assert
        A.CallTo(() => _domaine.ObtenirProfilAsync(A<ObtenirProfilRequete>._)).MustNotHaveHappened();
        A.CallTo(_authentification).MustNotHaveHappened();
        resultat.Should().BeOfType<RedirectHttpResult>();
    }

    private static ProfilDto Profil(string nom, string? courriel)
    {
        return new ProfilDto(nom, courriel, "AB12CD34", VisibiliteCollection.Privee, false, null);
    }

    private ClaimsPrincipal CreerUtilisateur(string nom, string? courriel, string role)
    {
        var revendications = new System.Collections.Generic.List<Claim>
        {
            new(ClaimTypes.NameIdentifier, _utilisateurId.ToString()),
            new(ClaimTypes.Name, nom),
            new(ClaimTypes.Role, role)
        };

        if (courriel is not null)
        {
            revendications.Add(new Claim(ClaimTypes.Email, courriel));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(revendications, "Google"));
    }

    private DefaultHttpContext CreerContexte(ClaimsPrincipal utilisateur)
    {
        var services = new ServiceCollection();
        services.AddSingleton(_authentification);

        return new DefaultHttpContext
        {
            RequestServices = services.BuildServiceProvider(),
            User = utilisateur
        };
    }
}
