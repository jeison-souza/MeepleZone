using FluentAssertions;
using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using MeepleZone.Systeme.Courriel.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Systeme.Courriel.Test;

public class AjoutCourrielTests
{
    private const string CleApi = "Courriel:Resend:CleApi";
    private const string CleExpediteur = "Courriel:Expediteur";
    private const string Expediteur = "MeepleZone <ne-pas-repondre@notifications.meeplezone.ca>";

    private static readonly MessageCourriel Message = new("personne@exemple.invalid", "Sujet", "Texte avec le lien", "<p/>");

    [Theory]
    [InlineData("re_cle_de_test", true, typeof(EnvoiCourrielResend))]
    [InlineData("re_cle_de_test", false, typeof(EnvoiCourrielResend))]
    [InlineData(null, true, typeof(EnvoiCourrielJournal))]
    [InlineData("   ", true, typeof(EnvoiCourrielJournal))]
    [InlineData(null, false, typeof(EnvoiCourrielIndisponible))]
    [InlineData("", false, typeof(EnvoiCourrielIndisponible))]
    public void AjouterCourriel_SelonLaCleEtLEnvironnement_ChoisitLEnvoi(string? cleApi, bool estDeveloppement, Type attendu)
    {
        // Arrange
        var services = CreerServices(new CollecteurJournal());
        services.AjouterCourriel(CreerConfiguration(cleApi, Expediteur), estDeveloppement);
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();

        // Act
        var envoi = portee.ServiceProvider.GetRequiredService<IEnvoiCourriel>();

        // Assert
        envoi.Should().BeOfType(attendu);
        portee.ServiceProvider.GetRequiredService<IRedacteurCourrielVerification>().Should().BeOfType<RedacteurCourrielVerification>();
    }

    [Fact]
    public async Task AjouterCourriel_EnDeveloppementSansCle_EcritLeTexteSansLeDestinataire()
    {
        // Arrange
        var journal = new CollecteurJournal();
        var services = CreerServices(journal);
        services.AjouterCourriel(CreerConfiguration(null, Expediteur), estDeveloppement: true);
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();

        // Act
        var envoye = await portee.ServiceProvider.GetRequiredService<IEnvoiCourriel>().EnvoyerAsync(Message);

        // Assert
        envoye.Should().BeTrue();
        journal.Messages.Should().ContainSingle().Which.Should().Contain("Texte avec le lien").And.NotContain("personne@");
    }

    [Fact]
    public async Task AjouterCourriel_HorsDeveloppementSansCle_NEnvoieRien()
    {
        // Arrange
        var journal = new CollecteurJournal();
        var services = CreerServices(journal);
        services.AjouterCourriel(CreerConfiguration(null, Expediteur), estDeveloppement: false);
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();

        // Act
        var envoye = await portee.ServiceProvider.GetRequiredService<IEnvoiCourriel>().EnvoyerAsync(Message);

        // Assert
        envoye.Should().BeFalse();
        journal.Messages.Should().BeEmpty();
    }

    [Fact]
    public void AjouterCourriel_AvecUneCleSansExpediteur_Refuse()
    {
        // Act
        var action = () => new ServiceCollection().AjouterCourriel(CreerConfiguration("re_cle_de_test", null), estDeveloppement: false);

        // Assert
        action.Should().Throw<InvalidOperationException>().WithMessage($"*{CleExpediteur}*");
    }

    [Fact]
    public async Task AjouterCourriel_AvecUneCle_SIdentifieAupresDeResend()
    {
        // Arrange
        var gestionnaireHttp = new GestionnaireHttpFactice();
        var services = CreerServices(new CollecteurJournal());
        services.AjouterCourriel(CreerConfiguration("re_cle_de_test", Expediteur), estDeveloppement: false);
        // Le client typé porte le nom de l'interface : cette configuration, ajoutée en dernier, remplace le réseau.
        services.AddHttpClient(nameof(IEnvoiCourriel)).ConfigurePrimaryHttpMessageHandler(() => gestionnaireHttp);
        using var fournisseur = services.BuildServiceProvider();
        using var portee = fournisseur.CreateScope();

        // Act
        await portee.ServiceProvider.GetRequiredService<IEnvoiCourriel>().EnvoyerAsync(Message);

        // Assert
        gestionnaireHttp.Adresse.Should().Be(new Uri("https://api.resend.com/emails"));
        gestionnaireHttp.Autorisation.Should().Be("Bearer re_cle_de_test");
        gestionnaireHttp.Agent.Should().Be("MeepleZone");
    }

    [Fact]
    public void AjouterCourriel_AvecUneCle_LimiteLAttenteADixSecondes()
    {
        // Arrange
        var services = CreerServices(new CollecteurJournal());
        services.AjouterCourriel(CreerConfiguration("re_cle_de_test", Expediteur), estDeveloppement: false);
        using var fournisseur = services.BuildServiceProvider();

        // Act
        var client = fournisseur.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(IEnvoiCourriel));

        // Assert
        client.Timeout.Should().Be(TimeSpan.FromSeconds(10));
    }

    private static ServiceCollection CreerServices(CollecteurJournal journal)
    {
        var services = new ServiceCollection();
        services.AddLogging(constructeur => constructeur.AddProvider(journal));

        return services;
    }

    private static IConfiguration CreerConfiguration(string? cleApi, string? expediteur)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [CleApi] = cleApi, [CleExpediteur] = expediteur })
            .Build();
    }
}
