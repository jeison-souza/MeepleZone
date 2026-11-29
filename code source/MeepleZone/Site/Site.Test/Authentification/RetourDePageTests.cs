using FluentAssertions;
using MeepleZone.Site.Authentification;
using MeepleZone.Site.Components.Pages;
using MeepleZone.Site.Components.Pages.Amis;
using MeepleZone.Site.Components.Pages.Collection;
using MeepleZone.Site.Components.Pages.Compte;
using System;
using Xunit;

namespace MeepleZone.Site.Test.Authentification;

public class RetourDePageTests
{
    private const string Chemin = "/page?filtre=1";

    [Theory]
    [InlineData(typeof(MaCollection))]
    [InlineData(typeof(MesAmis))]
    [InlineData(typeof(CollectionAmi))]
    [InlineData(typeof(Profil))]
    [InlineData(typeof(ConfirmationCourriel))]
    public void Pour_PageProtegee_ConserveLeChemin(Type page)
    {
        // Act
        var retour = RetourDePage.Pour(page, Chemin);

        // Assert
        retour.Should().Be(Chemin);
    }

    [Theory]
    [InlineData(typeof(APropos))]
    [InlineData(typeof(Conditions))]
    [InlineData(typeof(Confidentialite))]
    [InlineData(typeof(FaqSuppression))]
    public void Pour_PagePubliqueMarquee_ConserveLeChemin(Type page)
    {
        // Act
        var retour = RetourDePage.Pour(page, Chemin);

        // Assert
        retour.Should().Be(Chemin);
    }

    [Theory]
    [InlineData(typeof(CompteSupprime))]
    [InlineData(typeof(ConnexionRequise))]
    [InlineData(typeof(Introuvable))]
    [InlineData(typeof(Erreur))]
    [InlineData(typeof(Accueil))]
    public void Pour_PageNonMarquee_RetourneAccueil(Type page)
    {
        // Act
        var retour = RetourDePage.Pour(page, Chemin);

        // Assert
        retour.Should().Be(UrlRetour.Defaut);
    }

    [Fact]
    public void Pour_PageInconnue_RetourneAccueil()
    {
        // Act
        var retour = RetourDePage.Pour(null, Chemin);

        // Assert
        retour.Should().Be(UrlRetour.Defaut);
    }

    [Fact]
    public void Pour_PageAccepteeAvecCheminDangereux_RetourneAccueil()
    {
        // Act : la marque d'une page ne dispense pas de la vérification de l'adresse.
        var retour = RetourDePage.Pour(typeof(APropos), "//evil.com");

        // Assert
        retour.Should().Be(UrlRetour.Defaut);
    }
}
