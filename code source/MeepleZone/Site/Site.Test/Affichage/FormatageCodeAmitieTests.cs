using FluentAssertions;
using MeepleZone.Site.Affichage;
using Xunit;

namespace MeepleZone.Site.Test.Affichage;

public class FormatageCodeAmitieTests
{
    [Theory]
    [InlineData("AB3K9XQ2", "AB3K-9XQ2")]
    [InlineData("SYSTEME2", "SYST-EME2")]
    [InlineData("AB3K9XQ", "AB3K9XQ")]
    [InlineData("", "")]
    public void EnGroupes_PresenteLeCodeEnDeuxGroupesDeQuatre(string code, string attendu)
    {
        // Act / Assert
        FormatageCodeAmitie.EnGroupes(code).Should().Be(attendu);
    }
}
