using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Site.Affichage;
using System;
using Xunit;

namespace MeepleZone.Site.Test.Affichage;

public class MessagesPhotoTests
{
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
