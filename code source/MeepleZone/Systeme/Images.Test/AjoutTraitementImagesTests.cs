using FluentAssertions;
using MeepleZone.Systeme.Images.Contrats;
using MeepleZone.Systeme.Images.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MeepleZone.Systeme.Images.Test;

public class AjoutTraitementImagesTests
{
    [Fact]
    public void AjouterTraitementImages_EnToutTemps_InscritLAdaptateur()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AjouterTraitementImages();

        // Assert
        using var fournisseur = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        fournisseur.GetRequiredService<ITraitementImage>().Should().BeOfType<TraitementImageSkia>();
    }
}
