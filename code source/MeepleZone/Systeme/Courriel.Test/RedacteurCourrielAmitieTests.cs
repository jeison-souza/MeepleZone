using FluentAssertions;
using MeepleZone.Systeme.Courriel.Contrats.Modeles;
using Xunit;

namespace MeepleZone.Systeme.Courriel.Test;

public class RedacteurCourrielAmitieTests
{
    private const string Destinataire = "personne@exemple.invalid";
    private const string Lien = "https://exemple.invalid/amis";

    private readonly RedacteurCourrielAmitie _redacteur = new();

    [Fact]
    public void RedigerAvis_EnToutTemps_AdresseLeMessageAvecSonSujet()
    {
        // Act
        var message = _redacteur.RedigerAvis(Destinataire, "Camille", Lien);

        // Assert
        message.Destinataire.Should().Be(Destinataire);
        message.Sujet.Should().Be("Nouvelle demande d'amitié sur MeepleZone");
        message.Html.Should().Contain("Voir la demande");
    }

    [Fact]
    public void RedigerInvitation_EnToutTemps_AdresseLeMessageAvecSonSujet()
    {
        // Act
        var message = _redacteur.RedigerInvitation(Destinataire, "Camille", Lien);

        // Assert
        message.Destinataire.Should().Be(Destinataire);
        message.Sujet.Should().Be("Invitation à rejoindre MeepleZone");
        message.Html.Should().Contain("Se connecter à MeepleZone");
        message.Texte.Should().Contain("vérifiez ce courriel dans votre profil");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Rediger_EnToutTemps_PlaceLeNomEtLeLienSansMarqueurRestant(bool invitation)
    {
        // Act
        var message = Rediger(invitation, "Camille");

        // Assert
        message.Texte.Should().Contain("Camille").And.Contain($"\n{Lien}\n").And.NotContain("{{");
        message.Html.Should().Contain("Camille").And.Contain($"href=\"{Lien}\"").And.NotContain("{{");
        message.Images.Should().ContainSingle().Which.Identifiant.Should().Be("logo");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Rediger_NomAvecCaracteresDuHtml_LesEncodeDansLaVersionHtmlSeulement(bool invitation)
    {
        // Act
        var message = Rediger(invitation, "<b>Camille</b>");

        // Assert
        message.Texte.Should().Contain("<b>Camille</b>");
        message.Html.Should().Contain("&lt;b&gt;Camille&lt;/b&gt;").And.NotContain("<b>");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Rediger_NomSurPlusieursLignes_LeRameneSurUneLigne(bool invitation)
    {
        // Act
        var message = Rediger(invitation, "Camille\r\nObjet");

        // Assert
        message.Texte.Should().Contain("Camille  Objet");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Rediger_NomAvecUnMarqueur_LeLaisseTelQuel(bool invitation)
    {
        // Act
        var message = Rediger(invitation, "{{Lien}}");

        // Assert
        message.Texte.Should().Contain("{{Lien}}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Rediger_EnToutTemps_GardeLeNomHorsDeLObjet(bool invitation)
    {
        // Act
        var message = Rediger(invitation, "Camille");

        // Assert
        message.Sujet.Should().NotContain("Camille");
    }

    private MessageCourriel Rediger(bool invitation, string nom)
    {
        return invitation
            ? _redacteur.RedigerInvitation(Destinataire, nom, Lien)
            : _redacteur.RedigerAvis(Destinataire, nom, Lien);
    }
}
