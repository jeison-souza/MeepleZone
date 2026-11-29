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
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Courriels;

public class InscriptionVerificationCourrielTests
{
    private const string Cle = "VerificationCourriel:AdresseSite";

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

    private sealed class CollecteurJournal : ILoggerProvider, ILogger
    {
        public List<string> Messages { get; } = [];

        public ILogger CreateLogger(string categorie) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }

        public void Dispose()
        {
        }
    }
}
