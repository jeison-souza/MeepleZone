using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Site.Affichage;
using System;
using Xunit;

namespace MeepleZone.Site.Test.Affichage;

public class MessagesPhotoTests
{
    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    public void PourChoix_FormatAcceptePetitFichier_AucunMessage(string type)
    {
        // Act / Assert
        MessagesPhoto.PourChoix(5 * 1024 * 1024, type).Should().BeNull();
    }

    [Fact]
    public void PourChoix_PlusDe5Mo_NommeLaLimite()
    {
        // Act / Assert
        MessagesPhoto.PourChoix((5 * 1024 * 1024) + 1, "image/jpeg").Should().Contain("5 Mo");
    }

    [Theory]
    [InlineData("image/gif")]
    [InlineData("image/svg+xml")]
    [InlineData("")]
    public void PourChoix_AutreFormat_NommeLesFormatsAcceptes(string type)
    {
        // Act / Assert
        MessagesPhoto.PourChoix(1024, type).Should().Contain("JPEG, PNG ou WebP");
    }

    [Fact]
    public void PourOuverture_ImagePrete_AucunMessage()
    {
        // Act / Assert
        MessagesPhoto.PourOuverture("prete").Should().BeNull();
    }

    [Theory]
    [InlineData("trop-grande", "40 mégapixels")]
    [InlineData("illisible", "ne peut pas être lue")]
    [InlineData("inconnu", "ne peut pas être lue")]
    public void PourOuverture_ImageRefusee_DitPourquoi(string etat, string attendu)
    {
        // Act / Assert
        MessagesPhoto.PourOuverture(etat).Should().Contain(attendu);
    }

    [Fact]
    public void PourModification_PhotoModifiee_AucunMessage()
    {
        // Act / Assert
        MessagesPhoto.PourModification(StatutModificationPhoto.Modifiee).Should().BeNull();
    }

    [Fact]
    public void PourModification_ChaqueRefus_AUnMessage()
    {
        foreach (var statut in Enum.GetValues<StatutModificationPhoto>())
        {
            if (statut == StatutModificationPhoto.Modifiee)
            {
                continue;
            }

            // Act / Assert
            MessagesPhoto.PourModification(statut).Should().NotBeNullOrWhiteSpace(statut.ToString());
        }
    }

    [Theory]
    [InlineData(StatutModificationPhoto.FichierTropGros, "5 Mo")]
    [InlineData(StatutModificationPhoto.FormatNonPrisEnCharge, "JPEG, PNG ou WebP")]
    [InlineData(StatutModificationPhoto.ImageTropGrande, "40 mégapixels")]
    public void PourModification_UneLimiteDepassee_LaNomme(StatutModificationPhoto statut, string limite)
    {
        // Act / Assert
        MessagesPhoto.PourModification(statut).Should().Contain(limite);
    }

    [Theory]
    [InlineData(StatutRetraitPhoto.Retiree)]
    [InlineData(StatutRetraitPhoto.AucunePhoto)]
    public void PourRetrait_PlusDePhoto_AucunMessage(StatutRetraitPhoto statut)
    {
        // Act / Assert
        MessagesPhoto.PourRetrait(statut).Should().BeNull();
    }

    [Theory]
    [InlineData(StatutRetraitPhoto.Conflit)]
    [InlineData(StatutRetraitPhoto.CompteIntrouvable)]
    public void PourRetrait_Echec_AUnMessage(StatutRetraitPhoto statut)
    {
        // Act / Assert
        MessagesPhoto.PourRetrait(statut).Should().NotBeNullOrWhiteSpace();
    }
}
