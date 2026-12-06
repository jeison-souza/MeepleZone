using FluentAssertions;
using MeepleZone.Site.Courriels;
using System;
using Xunit;

namespace MeepleZone.Site.Test.Courriels;

public class LiensAmitieTests
{
    [Fact]
    public void Liens_AvecAdresseDuSite_SontCompletsEtNeGardentQueLOrigine()
    {
        // Arrange
        var liens = new LiensAmitie(new Uri("https://exemple.invalid/chemin?a=1"));

        // Act & Assert
        liens.Amis().Should().Be("https://exemple.invalid/amis");
        liens.Profil().Should().Be("https://exemple.invalid/profil");
    }

    [Fact]
    public void Liens_SansAdresseDuSite_SontRelatifs()
    {
        // Arrange
        var liens = new LiensAmitie(null);

        // Act & Assert
        liens.Amis().Should().Be("/amis");
        liens.Profil().Should().Be("/profil");
    }
}
