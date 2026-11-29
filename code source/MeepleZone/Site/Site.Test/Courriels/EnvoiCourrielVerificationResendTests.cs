using FluentAssertions;
using MeepleZone.Site.Courriels;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Courriels;

public class EnvoiCourrielVerificationResendTests
{
    private const string Courriel = "personne@exemple.invalid";
    private const string Expediteur = "MeepleZone <ne-pas-repondre@notifications.meeplezone.ca>";

    private readonly LienVerificationCourriel _lien = new(new EphemeralDataProtectionProvider());
    private readonly CollecteurJournal _journal = new();

    [Fact]
    public async Task EnvoyerAsync_MessageAccepte_RetourneVrai()
    {
        // Arrange
        var envoi = CreerEnvoi(new GestionnaireHttpFactice());

        // Act
        var envoye = await envoi.EnvoyerAsync(Courriel, Guid.CreateVersion7(), TimeSpan.FromHours(24));

        // Assert
        envoye.Should().BeTrue();
        _journal.Messages.Should().BeEmpty();
    }

    [Fact]
    public async Task EnvoyerAsync_DureeDeMoinsDUneMinute_AnnonceUneMinute()
    {
        // Arrange
        var gestionnaireHttp = new GestionnaireHttpFactice();
        var envoi = CreerEnvoi(gestionnaireHttp);

        // Act
        await envoi.EnvoyerAsync(Courriel, Guid.CreateVersion7(), TimeSpan.FromSeconds(30));

        // Assert
        using var corps = JsonDocument.Parse(gestionnaireHttp.Corps!);
        corps.RootElement.GetProperty("text").GetString().Should().Contain("valide pendant 1 minute.");
    }

    [Fact]
    public async Task EnvoyerAsync_Toujours_PosteLeLienAuDestinataire()
    {
        // Arrange
        var gestionnaireHttp = new GestionnaireHttpFactice();
        var envoi = CreerEnvoi(gestionnaireHttp);
        var demandeId = Guid.CreateVersion7();

        // Act
        await envoi.EnvoyerAsync(Courriel, demandeId, TimeSpan.FromHours(24));

        // Assert
        gestionnaireHttp.Methode.Should().Be(HttpMethod.Post);
        using var corps = JsonDocument.Parse(gestionnaireHttp.Corps!);
        var racine = corps.RootElement;
        racine.GetProperty("from").GetString().Should().Be(Expediteur);
        racine.GetProperty("to")[0].GetString().Should().Be(Courriel);
        racine.GetProperty("to").GetArrayLength().Should().Be(1);
        racine.GetProperty("subject").GetString().Should().Be("Vérification de votre courriel MeepleZone");

        var texte = racine.GetProperty("text").GetString()!;
        var debut = texte.IndexOf("https://", StringComparison.Ordinal);
        var lien = texte[debut..texte.IndexOf('\n', debut)];
        _lien.Lire(LienVerificationCourrielTests.ExtraireValeur(lien)).Should().Be(demandeId);
    }

    [Theory]
    [InlineData(1440, "24 heures")]
    [InlineData(60, "1 heure")]
    [InlineData(90, "90 minutes")]
    [InlineData(1, "1 minute")]
    public async Task EnvoyerAsync_SelonLaDuree_LAnnonceDansLeMessage(int minutes, string attendu)
    {
        // Arrange
        var gestionnaireHttp = new GestionnaireHttpFactice();
        var envoi = CreerEnvoi(gestionnaireHttp);

        // Act
        await envoi.EnvoyerAsync(Courriel, Guid.CreateVersion7(), TimeSpan.FromMinutes(minutes));

        // Assert
        using var corps = JsonDocument.Parse(gestionnaireHttp.Corps!);
        corps.RootElement.GetProperty("text").GetString().Should().Contain($"valide pendant {attendu}.");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task EnvoyerAsync_ServiceRefuse_RetourneFauxEtJournaliseSeulementLeStatut(HttpStatusCode statut)
    {
        // Arrange
        var envoi = CreerEnvoi(new GestionnaireHttpFactice(statut));

        // Act
        var envoye = await envoi.EnvoyerAsync(Courriel, Guid.CreateVersion7(), TimeSpan.FromHours(24));

        // Assert
        envoye.Should().BeFalse();
        _journal.Messages.Should().ContainSingle().Which.Should().Contain(((int)statut).ToString())
            .And.NotContain("personne@")
            .And.NotContain("verification-courriel");
    }

    [Theory]
    [InlineData(typeof(HttpRequestException))]
    [InlineData(typeof(TaskCanceledException))]
    public async Task EnvoyerAsync_ServiceInjoignable_RetourneFauxSansException(Type typeErreur)
    {
        // Arrange
        var erreur = (Exception)Activator.CreateInstance(typeErreur)!;
        var envoi = CreerEnvoi(new GestionnaireHttpFactice(erreur: erreur));

        // Act
        var envoye = await envoi.EnvoyerAsync(Courriel, Guid.CreateVersion7(), TimeSpan.FromHours(24));

        // Assert
        envoye.Should().BeFalse();
        _journal.Messages.Should().ContainSingle().Which.Should().NotContain("personne@")
            .And.NotContain("verification-courriel");
    }

    private EnvoiCourrielVerificationResend CreerEnvoi(GestionnaireHttpFactice gestionnaireHttp)
    {
        var client = new HttpClient(gestionnaireHttp) { BaseAddress = new Uri("https://api.resend.com/") };
        var parametres = new ParametresEnvoiCourriel(Expediteur, new Uri("https://exemple.invalid"));
        var fabrique = LoggerFactory.Create(constructeur => constructeur.AddProvider(_journal));

        return new EnvoiCourrielVerificationResend(client, _lien, parametres, fabrique.CreateLogger<EnvoiCourrielVerificationResend>());
    }
}
