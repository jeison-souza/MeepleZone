using FluentAssertions;
using MeepleZone.Site.Authentification.Suppression;
using System.Security.Claims;
using Xunit;

namespace MeepleZone.Site.Test.Authentification;

public class RedirectionPageAdieuTests
{
    [Fact]
    public void Destination_SessionAuthentifiee_RetourneLAccueil()
    {
        // Arrange
        var utilisateur = new ClaimsPrincipal(new ClaimsIdentity(authenticationType: "Essai"));

        // Act
        var destination = RedirectionPageAdieu.Destination(utilisateur);

        // Assert
        destination.Should().Be("/");
    }

    [Fact]
    public void Destination_SansSession_LaisseLaPageSAfficher()
    {
        // Arrange : une identité sans type d'authentification n'est pas connectée.
        var utilisateur = new ClaimsPrincipal(new ClaimsIdentity());

        // Act
        var destination = RedirectionPageAdieu.Destination(utilisateur);

        // Assert
        destination.Should().BeNull();
    }

    [Fact]
    public void Destination_AucuneIdentite_LaisseLaPageSAfficher()
    {
        // Act
        var destination = RedirectionPageAdieu.Destination(new ClaimsPrincipal());

        // Assert
        destination.Should().BeNull();
    }
}
