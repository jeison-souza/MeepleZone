using FluentAssertions;
using System;
using Xunit;

namespace MeepleZone.Systeme.Courriel.Test;

public class RedacteurCourrielVerificationTests
{
    private const string Lien = "https://exemple.invalid/verification-courriel?lien=abc";

    private readonly RedacteurCourrielVerification _redacteur = new();

    [Fact]
    public void Rediger_EnToutTemps_AdresseLeMessageAvecSonSujet()
    {
        // Act
        var message = _redacteur.Rediger("personne@exemple.invalid", Lien, TimeSpan.FromHours(24));

        // Assert
        message.Destinataire.Should().Be("personne@exemple.invalid");
        message.Sujet.Should().Be("Vérification de votre courriel MeepleZone");
    }

    [Fact]
    public void Rediger_EnToutTemps_PlaceLeLienDansLesDeuxVersionsSansMarqueurRestant()
    {
        // Act
        var message = _redacteur.Rediger("personne@exemple.invalid", Lien, TimeSpan.FromHours(24));

        // Assert
        message.Texte.Should().Contain($"\n{Lien}\n").And.NotContain("{{");
        message.Html.Should().Contain($"href=\"{Lien}\"").And.NotContain("{{");
    }

    [Fact]
    public void Rediger_LienAvecCaracteresDuHtml_LesEncodeDansLaVersionHtmlSeulement()
    {
        // Arrange
        const string lien = "https://exemple.invalid/?a=1&b=\"<2>";

        // Act
        var message = _redacteur.Rediger("personne@exemple.invalid", lien, TimeSpan.FromHours(24));

        // Assert
        message.Texte.Should().Contain(lien);
        message.Html.Should().Contain("a=1&amp;b=&quot;&lt;2&gt;").And.NotContain("<2>");
    }

    [Theory]
    [InlineData(86400, "24 heures")]
    [InlineData(3600, "1 heure")]
    [InlineData(5400, "90 minutes")]
    [InlineData(60, "1 minute")]
    [InlineData(30, "1 minute")]
    public void Rediger_SelonLaDuree_LAnnonceDansLesDeuxVersions(int secondes, string attendu)
    {
        // Act
        var message = _redacteur.Rediger("personne@exemple.invalid", Lien, TimeSpan.FromSeconds(secondes));

        // Assert
        message.Texte.Should().Contain($"valide pendant {attendu}.");
        message.Html.Should().Contain($"valide pendant <strong>{attendu}</strong>.");
    }

    [Fact]
    public void Rediger_EnToutTemps_JointLeLogoDesigneParLeHtml()
    {
        // Act
        var message = _redacteur.Rediger("personne@exemple.invalid", Lien, TimeSpan.FromHours(24));

        // Assert
        message.Html.Should().Contain("src=\"cid:logo\"");
        var logo = message.Images.Should().ContainSingle().Which;
        logo.Identifiant.Should().Be("logo");
        logo.NomFichier.Should().Be("logo.png");
        logo.TypeContenu.Should().Be("image/png");
        // Signature d'un fichier PNG.
        logo.Contenu.Should().StartWith(new byte[] { 0x89, 0x50, 0x4E, 0x47 });
    }

    [Fact]
    public void Rediger_EnToutTemps_PlaceLeContenuDansLeGabarit()
    {
        // Act
        var message = _redacteur.Rediger("personne@exemple.invalid", Lien, TimeSpan.FromHours(24));

        // Assert
        message.Html.Should().StartWith("<!DOCTYPE html>").And.Contain("Vérifier mon courriel").And.Contain("</html>");
    }
}
