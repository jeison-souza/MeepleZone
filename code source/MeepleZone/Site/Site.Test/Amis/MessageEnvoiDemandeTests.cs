using FluentAssertions;
using MeepleZone.Domaines.Amitie.Contrats.Enums;
using MeepleZone.Site.Amis;
using MudBlazor;
using System;
using Xunit;

namespace MeepleZone.Site.Test.Amis;

public class MessageEnvoiDemandeTests
{
    [Theory]
    [InlineData(StatutEnvoiDemande.Envoyee, Severity.Success, true)]
    [InlineData(StatutEnvoiDemande.Acceptee, Severity.Success, true)]
    [InlineData(StatutEnvoiDemande.DejaAmis, Severity.Info, false)]
    [InlineData(StatutEnvoiDemande.DemandeASoiMeme, Severity.Warning, false)]
    [InlineData(StatutEnvoiDemande.CodeIntrouvable, Severity.Error, false)]
    [InlineData(StatutEnvoiDemande.SaisieInvalide, Severity.Error, false)]
    [InlineData(StatutEnvoiDemande.LimiteAtteinte, Severity.Warning, false)]
    [InlineData(StatutEnvoiDemande.LimiteCourrielAtteinte, Severity.Warning, false)]
    public void Pour_ChaqueStatut_DonneLaGraviteEtIndiqueSiLaFenetreSeFerme(StatutEnvoiDemande statut, Severity gravite, bool reussi)
    {
        // Act
        var message = MessageEnvoiDemande.Pour(statut);

        // Assert
        message.Gravite.Should().Be(gravite);
        message.Reussi.Should().Be(reussi);
        message.Texte.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData(StatutEnvoiDemande.DemandeASoiMeme)]
    [InlineData(StatutEnvoiDemande.SaisieInvalide)]
    public void Pour_RefusParCourriel_ParleDuCourrielEtNonDuCode(StatutEnvoiDemande statut)
    {
        // Act
        var message = MessageEnvoiDemande.Pour(statut, parCourriel: true);

        // Assert
        message.Texte.Should().Contain("courriel").And.NotContain("code");
    }

    [Fact]
    public void Pour_EnvoyeeParCourriel_AnnonceLaConditionDeVerification()
    {
        // Act
        var message = MessageEnvoiDemande.Pour(StatutEnvoiDemande.Envoyee, parCourriel: true);

        // Assert : la réponse ne dit jamais si un compte existe à cette adresse (ADR 0004).
        message.Reussi.Should().BeTrue();
        message.Texte.Should().Contain("vérifié");
    }

    [Fact]
    public void Pour_StatutsDifferents_DonneDesTextesDifferents()
    {
        // Act / Assert
        Enum.GetValues<StatutEnvoiDemande>()
            .Should().OnlyHaveUniqueItems(statut => MessageEnvoiDemande.Pour(statut).Texte);
    }
}
