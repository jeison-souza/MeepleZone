using FakeItEasy;
using FluentAssertions;
using MeepleZone.Site.Courriels;
using MeepleZone.Site.Extensions;
using MeepleZone.Systeme.Courriel.Contrats;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using Xunit;

namespace MeepleZone.Site.Test.Courriels;

public class InscriptionVerificationCourrielTests
{
    private const string Cle = "VerificationCourriel:AdresseSite";
    private const string CleApi = "Courriel:Resend:CleApi";

    [Theory]
    [InlineData("Development", null)]
    [InlineData("Development", "re_cle_de_test")]
    [InlineData("Production", "re_cle_de_test")]
    public void AjouterVerificationCourriel_EnvoiPossible_PlaceLAdresseDuSiteDansLeLien(string nom, string? cleApi)
    {
        // Arrange
        var services = CreerServices();
        services.AjouterVerificationCourriel(CreerConfiguration("https://exemple.invalid", cleApi), CreerEnvironnement(nom));
        using var fournisseur = services.BuildServiceProvider();
        var demandeId = Guid.CreateVersion7();

        // Act
        var lien = fournisseur.GetRequiredService<ILienVerificationCourriel>().Construire(demandeId);

        // Assert
        lien.Should().StartWith("https://exemple.invalid/verification-courriel?lien=");
        fournisseur.GetRequiredService<LienVerificationCourriel>()
            .Lire(LienVerificationCourrielTests.ExtraireValeur(lien)).Should().Be(demandeId);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void AjouterVerificationCourriel_HorsDeveloppementSansCle_NExigePasDAdresse(string nom)
    {
        // Arrange
        var services = CreerServices();

        // Act
        services.AjouterVerificationCourriel(CreerConfiguration(null, null), CreerEnvironnement(nom));

        // Assert
        using var fournisseur = services.BuildServiceProvider();
        var action = () => fournisseur.GetRequiredService<ILienVerificationCourriel>().Construire(Guid.CreateVersion7());
        action.Should().NotThrow();
    }

    [Theory]
    [InlineData("Development", null, null)]
    [InlineData("Development", "", null)]
    [InlineData("Development", "localhost:7095", null)]
    [InlineData("Development", "/verification", null)]
    [InlineData("Development", "ftp://exemple.invalid", null)]
    [InlineData("Production", null, "re_cle_de_test")]
    [InlineData("Production", "ftp://exemple.invalid", null)]
    public void AjouterVerificationCourriel_AdresseRequiseOuDonneeMaisInvalide_Refuse(string nom, string? adresse, string? cleApi)
    {
        // Act
        var action = () => new ServiceCollection()
            .AjouterVerificationCourriel(CreerConfiguration(adresse, cleApi), CreerEnvironnement(nom));

        // Assert
        action.Should().Throw<InvalidOperationException>().WithMessage($"*{Cle}*");
    }

    private static ServiceCollection CreerServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        services.AddLogging();

        return services;
    }

    private static IConfiguration CreerConfiguration(string? adresse, string? cleApi)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [Cle] = adresse,
                [CleApi] = cleApi,
                ["Courriel:Expediteur"] = "MeepleZone <ne-pas-repondre@notifications.meeplezone.ca>",
            })
            .Build();
    }

    private static IHostEnvironment CreerEnvironnement(string nom)
    {
        var environnement = A.Fake<IHostEnvironment>();
        A.CallTo(() => environnement.EnvironmentName).Returns(nom);

        return environnement;
    }
}
