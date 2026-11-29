using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Site.Affichage;
using MudBlazor;
using System;
using Xunit;

namespace MeepleZone.Site.Test.Affichage;

public class MessagesVerificationCourrielTests
{
    [Theory]
    [InlineData(StatutDemandeVerification.Envoyee, Severity.Success)]
    [InlineData(StatutDemandeVerification.AucunCourriel, Severity.Warning)]
    [InlineData(StatutDemandeVerification.DejaVerifie, Severity.Info)]
    [InlineData(StatutDemandeVerification.CourrielDejaUtilise, Severity.Error)]
    [InlineData(StatutDemandeVerification.TropTot, Severity.Warning)]
    [InlineData(StatutDemandeVerification.LimiteAtteinte, Severity.Warning)]
    [InlineData(StatutDemandeVerification.EnvoiImpossible, Severity.Warning)]
    [InlineData(StatutDemandeVerification.CompteIntrouvable, Severity.Error)]
    public void PourDemande_ChaqueStatut_DonneLaGraviteAttendue(StatutDemandeVerification statut, Severity gravite)
    {
        // Act
        var message = MessagesVerificationCourriel.PourDemande(statut, "marie@exemple.ca");

        // Assert
        message.Gravite.Should().Be(gravite);
        message.Texte.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void PourDemande_Envoyee_NommeLAdresseDestinataire()
    {
        // Act / Assert
        MessagesVerificationCourriel.PourDemande(StatutDemandeVerification.Envoyee, "marie@exemple.ca")
            .Texte.Should().Contain("marie@exemple.ca");
    }

    [Theory]
    [InlineData(StatutConfirmationCourriel.Verifie, Severity.Success)]
    [InlineData(StatutConfirmationCourriel.LienInvalide, Severity.Error)]
    [InlineData(StatutConfirmationCourriel.LienExpire, Severity.Warning)]
    [InlineData(StatutConfirmationCourriel.CourrielDejaUtilise, Severity.Error)]
    [InlineData(StatutConfirmationCourriel.CompteIntrouvable, Severity.Error)]
    public void PourConfirmation_ChaqueStatut_DonneLaGraviteAttendue(StatutConfirmationCourriel statut, Severity gravite)
    {
        // Act
        var message = MessagesVerificationCourriel.PourConfirmation(statut);

        // Assert
        message.Gravite.Should().Be(gravite);
        message.Titre.Should().NotBeNullOrWhiteSpace();
        message.Texte.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void PourConfirmation_StatutsDifferents_DonneDesTextesDifferents()
    {
        // Act / Assert
        Enum.GetValues<StatutConfirmationCourriel>()
            .Should().OnlyHaveUniqueItems(statut => MessagesVerificationCourriel.PourConfirmation(statut).Texte);
    }
}
