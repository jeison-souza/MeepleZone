using FluentAssertions;
using MeepleZone.Domaines.Amitie;
using MeepleZone.Domaines.Compte;
using MeepleZone.Site.Extensions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using System;
using System.Collections.Generic;
using System.Net;
using Xunit;

namespace MeepleZone.Site.Test.Extensions;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void ConfigurerEnTetesTransmis_ProxyDeclare_NeFaitConfianceQuACeProxy()
    {
        // Arrange
        var configuration = CreerConfiguration(new()
        {
            ["EnTetesTransmis:Proxys:0"] = "192.0.2.10"
        });

        // Act
        var options = ObtenirOptions(configuration);

        // Assert
        options.KnownProxies.Should().Equal(IPAddress.Parse("192.0.2.10"));
        options.KnownIPNetworks.Should().BeEmpty();
    }

    [Fact]
    public void ConfigurerEnTetesTransmis_ReseauDeclare_AjouteLaPlage()
    {
        // Arrange
        var configuration = CreerConfiguration(new()
        {
            ["EnTetesTransmis:Reseaux:0"] = "198.51.100.0/24"
        });

        // Act
        var options = ObtenirOptions(configuration);

        // Assert
        options.KnownIPNetworks.Should().ContainSingle()
            .Which.Contains(IPAddress.Parse("198.51.100.7")).Should().BeTrue();
        options.KnownProxies.Should().BeEmpty();
    }

    [Fact]
    public void ConfigurerEnTetesTransmis_AucunProxyDeclare_GardeLesValeursParDefautDuFramework()
    {
        // Arrange
        var configuration = CreerConfiguration(new());

        // Act
        var options = ObtenirOptions(configuration);

        // Assert
        options.KnownProxies.Should().Contain(IPAddress.IPv6Loopback);
    }

    [Fact]
    public void ConfigurerEnTetesTransmis_Toujours_TransmetLeSchemaEtLAdresseSeulement()
    {
        // Arrange
        var configuration = CreerConfiguration(new());

        // Act
        var options = ObtenirOptions(configuration);

        // Assert
        options.ForwardedHeaders.Should().Be(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
    }

    [Fact]
    public void ConfigurerProtectionDonnees_RepertoireDeclare_ConserveLesClesDansCeRepertoire()
    {
        // Arrange
        var repertoire = System.IO.Path.Combine(System.IO.Path.GetTempPath(), System.IO.Path.GetRandomFileName());
        var configuration = CreerConfiguration(new()
        {
            ["ProtectionDonnees:Repertoire"] = repertoire
        });
        var services = new ServiceCollection();

        // Act
        services.ConfigurerProtectionDonnees(configuration);
        var options = services.BuildServiceProvider()
            .GetRequiredService<IOptions<Microsoft.AspNetCore.DataProtection.KeyManagement.KeyManagementOptions>>().Value;

        // Assert
        options.XmlRepository.Should().NotBeNull();
        options.XmlRepository!.Should().BeOfType<Microsoft.AspNetCore.DataProtection.Repositories.FileSystemXmlRepository>();
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void ConfigurerAntiforgery_CookieDuJeton_PorteSecureSeulementEnHttps(bool enHttps, bool secureAttendu)
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.ConfigurerAntiforgery();
        using var fournisseur = services.BuildServiceProvider();
        var contexte = new DefaultHttpContext { RequestServices = fournisseur };
        contexte.Request.IsHttps = enHttps;

        // Act
        fournisseur.GetRequiredService<IAntiforgery>().GetAndStoreTokens(contexte);

        // Assert
        var cookie = SetCookieHeaderValue.Parse(contexte.Response.Headers.SetCookie.ToString());
        cookie.Secure.Should().Be(secureAttendu);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("12", 12)]
    public void ConfigurerParametresAmitie_LimiteDeclaree_LAppliquer(string valeur, int attendue)
    {
        // Arrange
        var configuration = CreerConfiguration(new()
        {
            ["Amitie:LimiteDemandesEnvoyees"] = valeur
        });

        // Act
        var parametres = ObtenirParametresAmitie(configuration);

        // Assert
        parametres.LimiteDemandesEnvoyees.Should().Be(attendue);
    }

    [Fact]
    public void ConfigurerParametresAmitie_AucuneValeur_GarderLaLimiteDeCinq()
    {
        // Act
        var parametres = ObtenirParametresAmitie(CreerConfiguration(new()));

        // Assert
        parametres.LimiteDemandesEnvoyees.Should().Be(5);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("cinq")]
    public void ConfigurerParametresAmitie_ValeurInvalide_LeverInvalidOperationException(string valeur)
    {
        // Arrange
        var configuration = CreerConfiguration(new()
        {
            ["Amitie:LimiteDemandesEnvoyees"] = valeur
        });

        // Act
        var act = () => new ServiceCollection().ConfigurerParametresAmitie(configuration);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ConfigurerParametresVerificationCourriel_ValeursDeclarees_LesAppliquer()
    {
        // Arrange
        var configuration = CreerConfiguration(new()
        {
            ["VerificationCourriel:DureeValidite"] = "2.00:00:00",
            ["VerificationCourriel:IntervalleMinimal"] = "00:05:00",
            ["VerificationCourriel:MaximumParCompte"] = "8",
            ["VerificationCourriel:MaximumParAdresse"] = "2"
        });

        // Act
        var parametres = ObtenirParametresVerification(configuration);

        // Assert
        parametres.DureeValidite.Should().Be(TimeSpan.FromDays(2));
        parametres.IntervalleMinimal.Should().Be(TimeSpan.FromMinutes(5));
        parametres.MaximumParCompte.Should().Be(8);
        parametres.MaximumParAdresse.Should().Be(2);
    }

    [Fact]
    public void ConfigurerParametresVerificationCourriel_AucuneValeur_GarderCellesDeLAdr()
    {
        // Act
        var parametres = ObtenirParametresVerification(CreerConfiguration(new()));

        // Assert
        parametres.DureeValidite.Should().Be(TimeSpan.FromHours(24));
        parametres.MaximumParCompte.Should().Be(5);
    }

    [Theory]
    [InlineData("DureeValidite", "00:00:00")]
    [InlineData("IntervalleMinimal", "-00:01:00")]
    [InlineData("MaximumParCompte", "0")]
    [InlineData("MaximumParAdresse", "-1")]
    [InlineData("DureeValidite", "demain")]
    public void ConfigurerParametresVerificationCourriel_ValeurInvalide_LeverInvalidOperationException(string cle, string valeur)
    {
        // Arrange
        var configuration = CreerConfiguration(new()
        {
            [$"VerificationCourriel:{cle}"] = valeur
        });

        // Act
        var act = () => new ServiceCollection().ConfigurerParametresVerificationCourriel(configuration);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    private static ParametresVerificationCourriel ObtenirParametresVerification(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.ConfigurerParametresVerificationCourriel(configuration);

        return services.BuildServiceProvider().GetRequiredService<ParametresVerificationCourriel>();
    }

    private static ParametresAmitie ObtenirParametresAmitie(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.ConfigurerParametresAmitie(configuration);

        return services.BuildServiceProvider().GetRequiredService<ParametresAmitie>();
    }

    private static IConfiguration CreerConfiguration(Dictionary<string, string?> valeurs)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(valeurs).Build();
    }

    private static ForwardedHeadersOptions ObtenirOptions(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.ConfigurerEnTetesTransmis(configuration);

        return services.BuildServiceProvider().GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
    }
}
