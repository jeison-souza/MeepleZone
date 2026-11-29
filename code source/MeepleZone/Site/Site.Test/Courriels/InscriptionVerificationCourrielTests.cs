using FakeItEasy;
using FluentAssertions;
using MeepleZone.Site.Courriels;
using MeepleZone.Site.Extensions;
using MeepleZone.Systeme.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Courriels;

public class InscriptionVerificationCourrielTests
{
    private const string Cle = "VerificationCourriel:AdresseSite";
    private const string CleApi = "Courriel:Resend:CleApi";
    private const string CleExpediteur = "Courriel:Expediteur";

    [Fact]
    public async Task AjouterVerificationCourriel_EnDeveloppement_EcritLeLienDansLeJournal()
    {
        // Arrange
        var journal = new CollecteurJournal();
        var services = CreerServices(journal);
        services.AjouterVerificationCourriel(CreerConfiguration("https://exemple.invalid"), CreerEnvironnement(Environments.Development));
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();
        var demandeId = Guid.CreateVersion7();

        // Act
        var envoye = await portee.ServiceProvider.GetRequiredService<IEnvoiCourrielVerification>()
            .EnvoyerAsync("personne@exemple.invalid", demandeId, TimeSpan.FromHours(24));

        // Assert
        envoye.Should().BeTrue();
        var message = journal.Messages.Should().ContainSingle().Which;
        message.Should().NotContain("personne@");
        var lien = message[message.IndexOf("https://", StringComparison.Ordinal)..];
        portee.ServiceProvider.GetRequiredService<LienVerificationCourriel>()
            .Lire(LienVerificationCourrielTests.ExtraireValeur(lien)).Should().Be(demandeId);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task AjouterVerificationCourriel_HorsDeveloppement_NEnvoieRienEtNExigePasDAdresse(string nom)
    {
        // Arrange
        var journal = new CollecteurJournal();
        var services = CreerServices(journal);
        services.AjouterVerificationCourriel(CreerConfiguration(null), CreerEnvironnement(nom));
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();

        // Act
        var envoi = portee.ServiceProvider.GetRequiredService<IEnvoiCourrielVerification>();
        var envoye = await envoi.EnvoyerAsync("personne@exemple.invalid", Guid.CreateVersion7(), TimeSpan.FromHours(24));

        // Assert
        envoi.Should().BeOfType<EnvoiCourrielVerificationIndisponible>();
        envoye.Should().BeFalse();
        journal.Messages.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("localhost:7095")]
    [InlineData("/verification")]
    [InlineData("ftp://exemple.invalid")]
    public void AjouterVerificationCourriel_EnDeveloppementSansAdresseValide_Refuse(string? adresse)
    {
        // Act
        var action = () => new ServiceCollection()
            .AjouterVerificationCourriel(CreerConfiguration(adresse), CreerEnvironnement(Environments.Development));

        // Assert
        action.Should().Throw<InvalidOperationException>().WithMessage($"*{Cle}*");
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void AjouterVerificationCourriel_AvecUneCle_EnvoieParResend(string nom)
    {
        // Arrange
        var services = CreerServices(new CollecteurJournal());
        services.AjouterVerificationCourriel(CreerConfigurationResend("re_cle_de_test"), CreerEnvironnement(nom));
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();

        // Act
        var envoi = portee.ServiceProvider.GetRequiredService<IEnvoiCourrielVerification>();

        // Assert
        envoi.Should().BeOfType<EnvoiCourrielVerificationResend>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AjouterVerificationCourriel_EnProductionAvecUneCleVide_RendLEnvoiIndisponible(string cleApi)
    {
        // Arrange
        var services = CreerServices(new CollecteurJournal());
        services.AjouterVerificationCourriel(CreerConfigurationResend(cleApi), CreerEnvironnement(Environments.Production));
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();

        // Act
        var envoi = portee.ServiceProvider.GetRequiredService<IEnvoiCourrielVerification>();

        // Assert
        envoi.Should().BeOfType<EnvoiCourrielVerificationIndisponible>();
    }

    [Theory]
    [InlineData(Cle)]
    [InlineData(CleExpediteur)]
    public void AjouterVerificationCourriel_AvecUneCleEtUnParametreAbsent_Refuse(string parametre)
    {
        // Arrange
        var configuration = CreerConfigurationResend("re_cle_de_test", parametre);

        // Act
        var action = () => new ServiceCollection()
            .AjouterVerificationCourriel(configuration, CreerEnvironnement(Environments.Production));

        // Assert
        action.Should().Throw<InvalidOperationException>().WithMessage($"*{parametre}*");
    }

    [Fact]
    public async Task AjouterVerificationCourriel_AvecUneCle_SIdentifieAupresDeResend()
    {
        // Arrange
        var gestionnaireHttp = new GestionnaireHttpFactice();
        var services = CreerServices(new CollecteurJournal());
        services.AjouterVerificationCourriel(CreerConfigurationResend("re_cle_de_test"), CreerEnvironnement(Environments.Production));
        // Le client typé porte le nom de l'interface : cette configuration, ajoutée en dernier, remplace le réseau.
        services.AddHttpClient(nameof(IEnvoiCourrielVerification)).ConfigurePrimaryHttpMessageHandler(() => gestionnaireHttp);
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();

        // Act
        await portee.ServiceProvider.GetRequiredService<IEnvoiCourrielVerification>()
            .EnvoyerAsync("personne@exemple.invalid", Guid.CreateVersion7(), TimeSpan.FromHours(24));

        // Assert
        gestionnaireHttp.Adresse.Should().Be(new Uri("https://api.resend.com/emails"));
        gestionnaireHttp.Autorisation.Should().Be("Bearer re_cle_de_test");
        gestionnaireHttp.Agent.Should().Be("MeepleZone");
    }

    [Fact]
    public void AjouterVerificationCourriel_AvecUneCle_LimiteLAttenteADixSecondes()
    {
        // Arrange
        var services = CreerServices(new CollecteurJournal());
        services.AjouterVerificationCourriel(CreerConfigurationResend("re_cle_de_test"), CreerEnvironnement(Environments.Production));
        using var fournisseur = services.BuildServiceProvider();

        // Act
        var client = fournisseur.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(IEnvoiCourrielVerification));

        // Assert
        client.Timeout.Should().Be(TimeSpan.FromSeconds(10));
    }

    private static IConfiguration CreerConfigurationResend(string cleApi, string? parametreAbsent = null)
    {
        var valeurs = new Dictionary<string, string?>
        {
            [Cle] = "https://exemple.invalid",
            [CleApi] = cleApi,
            [CleExpediteur] = "MeepleZone <ne-pas-repondre@notifications.meeplezone.ca>",
        };

        if (parametreAbsent is not null)
        {
            valeurs.Remove(parametreAbsent);
        }

        return new ConfigurationBuilder().AddInMemoryCollection(valeurs).Build();
    }

    private static ServiceCollection CreerServices(CollecteurJournal journal)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        services.AddLogging(constructeur => constructeur.AddProvider(journal));

        return services;
    }

    private static IConfiguration CreerConfiguration(string? adresse)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [Cle] = adresse })
            .Build();
    }

    private static IHostEnvironment CreerEnvironnement(string nom)
    {
        var environnement = A.Fake<IHostEnvironment>();
        A.CallTo(() => environnement.EnvironmentName).Returns(nom);

        return environnement;
    }
}
