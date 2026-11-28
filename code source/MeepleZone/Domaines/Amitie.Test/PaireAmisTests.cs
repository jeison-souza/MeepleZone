using FluentAssertions;
using System;
using Xunit;

namespace MeepleZone.Domaines.Amitie.Test;

public class PaireAmisTests
{
    // L'ordre attendu est celui de PostgreSQL : octet par octet, y compris quand le premier bit est à 1.
    [Theory]
    [InlineData("10000000-0000-0000-0000-000000000000", "f0000000-0000-0000-0000-000000000000")]
    [InlineData("7fffffff-0000-0000-0000-000000000000", "80000000-0000-0000-0000-000000000000")]
    [InlineData("00000000-7fff-0000-0000-000000000000", "00000000-8000-0000-0000-000000000000")]
    [InlineData("00000000-0000-0000-7f00-000000000000", "00000000-0000-0000-8000-000000000000")]
    [InlineData("019a0000-0000-7000-8000-000000000001", "019a0000-0000-7000-8000-000000000002")]
    public void Creer_DansUnSensOuLAutre_PlacerLePlusPetitIdentifiantEnPremier(string petit, string grand)
    {
        // Arrange
        var premier = Guid.Parse(petit);
        var second = Guid.Parse(grand);

        // Act
        var dansLOrdre = PaireAmis.Creer(premier, second);
        var inverse = PaireAmis.Creer(second, premier);

        // Assert
        dansLOrdre.UtilisateurAId.Should().Be(premier);
        dansLOrdre.UtilisateurBId.Should().Be(second);
        inverse.UtilisateurAId.Should().Be(premier);
        inverse.UtilisateurBId.Should().Be(second);
    }
}
