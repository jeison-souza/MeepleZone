using FluentAssertions;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using Microsoft.Extensions.Logging;
using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Systeme.Courriel.Test;

public class EnvoiCourrielResendTests
{
    private const string Expediteur = "MeepleZone <ne-pas-repondre@notifications.meeplezone.ca>";

    private static readonly MessageCourriel Message =
        new("personne@exemple.invalid", "Sujet", "Texte avec lien-secret", "<p>HTML avec lien-secret</p>");

    private readonly CollecteurJournal _journal = new();

    [Fact]
    public async Task EnvoyerAsync_MessageAccepte_RetourneVraiSansRienJournaliser()
    {
        // Arrange
        var envoi = CreerEnvoi(new GestionnaireHttpFactice());

        // Act
        var envoye = await envoi.EnvoyerAsync(Message);

        // Assert
        envoye.Should().BeTrue();
        _journal.Messages.Should().BeEmpty();
    }

    [Fact]
    public async Task EnvoyerAsync_SansImage_PosteLeMessageSansPieceJointe()
    {
        // Arrange
        var gestionnaireHttp = new GestionnaireHttpFactice();
        var envoi = CreerEnvoi(gestionnaireHttp);

        // Act
        await envoi.EnvoyerAsync(Message);

        // Assert
        gestionnaireHttp.Methode.Should().Be(HttpMethod.Post);
        using var corps = JsonDocument.Parse(gestionnaireHttp.Corps!);
        var racine = corps.RootElement;
        racine.GetProperty("from").GetString().Should().Be(Expediteur);
        racine.GetProperty("to").GetArrayLength().Should().Be(1);
        racine.GetProperty("to")[0].GetString().Should().Be("personne@exemple.invalid");
        racine.GetProperty("subject").GetString().Should().Be("Sujet");
        racine.GetProperty("text").GetString().Should().Be("Texte avec lien-secret");
        racine.GetProperty("html").GetString().Should().Be("<p>HTML avec lien-secret</p>");
        racine.TryGetProperty("attachments", out _).Should().BeFalse();
    }

    // Noms des champs : documentation de l'API de Resend sur les images dans le message.
    [Fact]
    public async Task EnvoyerAsync_AvecImage_LaJointEnBase64AvecSonIdentifiant()
    {
        // Arrange
        var gestionnaireHttp = new GestionnaireHttpFactice();
        var envoi = CreerEnvoi(gestionnaireHttp);
        var message = Message with { Images = [new ImageCourriel("logo", "logo.png", "image/png", [1, 2, 3])] };

        // Act
        await envoi.EnvoyerAsync(message);

        // Assert
        using var corps = JsonDocument.Parse(gestionnaireHttp.Corps!);
        var piece = corps.RootElement.GetProperty("attachments")[0];
        piece.GetProperty("content").GetString().Should().Be("AQID");
        piece.GetProperty("filename").GetString().Should().Be("logo.png");
        piece.GetProperty("content_id").GetString().Should().Be("logo");
        piece.GetProperty("content_type").GetString().Should().Be("image/png");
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
        var envoye = await envoi.EnvoyerAsync(Message);

        // Assert
        envoye.Should().BeFalse();
        _journal.Messages.Should().ContainSingle().Which.Should().Contain(((int)statut).ToString())
            .And.NotContain("personne@")
            .And.NotContain("lien-secret");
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
        var envoye = await envoi.EnvoyerAsync(Message);

        // Assert
        envoye.Should().BeFalse();
        _journal.Messages.Should().ContainSingle().Which.Should().NotContain("personne@")
            .And.NotContain("lien-secret");
    }

    private EnvoiCourrielResend CreerEnvoi(GestionnaireHttpFactice gestionnaireHttp)
    {
        var client = new HttpClient(gestionnaireHttp) { BaseAddress = new Uri("https://api.resend.com/") };
        var fabrique = LoggerFactory.Create(constructeur => constructeur.AddProvider(_journal));

        return new EnvoiCourrielResend(client, new ParametresResend(Expediteur), fabrique.CreateLogger<EnvoiCourrielResend>());
    }
}
