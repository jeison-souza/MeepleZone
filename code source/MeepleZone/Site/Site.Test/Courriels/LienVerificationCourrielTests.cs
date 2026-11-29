using FluentAssertions;
using MeepleZone.Site.Courriels;
using Microsoft.AspNetCore.DataProtection;
using System;
using Xunit;

namespace MeepleZone.Site.Test.Courriels;

public class LienVerificationCourrielTests
{
    private static readonly Uri AdresseSite = new("https://exemple.invalid");

    private readonly EphemeralDataProtectionProvider _fournisseur = new();

    [Fact]
    public void Construire_EnToutTemps_MeneALaPageDeVerificationSansMontrerLIdentifiant()
    {
        // Arrange
        var lien = new LienVerificationCourriel(_fournisseur, AdresseSite);
        var demandeId = Guid.CreateVersion7();

        // Act
        var resultat = lien.Construire(demandeId);

        // Assert
        resultat.Should().StartWith("https://exemple.invalid/verification-courriel?lien=");
        resultat.Should().NotContain(demandeId.ToString("N")).And.NotContain(demandeId.ToString("D"));
    }

    [Theory]
    [InlineData("https://localhost:7095/", "https://localhost:7095/verification-courriel?")]
    [InlineData("http://localhost:5032", "http://localhost:5032/verification-courriel?")]
    public void Construire_SelonLAdresseDuSite_GardeLeSchemaEtLePort(string adresse, string debutAttendu)
    {
        // Act
        var resultat = new LienVerificationCourriel(_fournisseur, new Uri(adresse)).Construire(Guid.CreateVersion7());

        // Assert
        resultat.Should().StartWith(debutAttendu);
    }

    [Fact]
    public void Lire_ValeurDUnLienConstruit_RetourneLIdentifiant()
    {
        // Arrange
        var lien = new LienVerificationCourriel(_fournisseur, AdresseSite);
        var demandeId = Guid.CreateVersion7();

        // Act
        var resultat = lien.Lire(ExtraireValeur(lien.Construire(demandeId)));

        // Assert
        resultat.Should().Be(demandeId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("pas un lien")]
    [InlineData("019f00000000700080000000000000e1")]
    public void Lire_ValeurAbsenteOuNonProtegee_NeRetourneRien(string? valeur)
    {
        // Act
        var resultat = new LienVerificationCourriel(_fournisseur, AdresseSite).Lire(valeur);

        // Assert
        resultat.Should().BeNull();
    }

    [Fact]
    public void Lire_ValeurModifiee_NeRetourneRien()
    {
        // Arrange
        var lien = new LienVerificationCourriel(_fournisseur, AdresseSite);
        var valeur = ExtraireValeur(lien.Construire(Guid.CreateVersion7()));
        var milieu = valeur.Length / 2;
        var autreCaractere = valeur[milieu] == 'A' ? 'B' : 'A';

        // Act
        var resultat = lien.Lire(valeur[..milieu] + autreCaractere + valeur[(milieu + 1)..]);

        // Assert
        resultat.Should().BeNull();
    }

    [Fact]
    public void Lire_ValeurProtegeeAvecDAutresCles_NeRetourneRien()
    {
        // Arrange
        var autre = new LienVerificationCourriel(new EphemeralDataProtectionProvider(), AdresseSite);
        var valeur = ExtraireValeur(autre.Construire(Guid.CreateVersion7()));

        // Act
        var resultat = new LienVerificationCourriel(_fournisseur, AdresseSite).Lire(valeur);

        // Assert
        resultat.Should().BeNull();
    }

    [Fact]
    public void Lire_ValeurProtegeePourUnAutreUsage_NeRetourneRien()
    {
        // Arrange
        var valeur = _fournisseur.CreateProtector("AutreUsage").Protect(Guid.CreateVersion7().ToString("N"));

        // Act
        var resultat = new LienVerificationCourriel(_fournisseur, AdresseSite).Lire(valeur);

        // Assert
        resultat.Should().BeNull();
    }

    // La page reçoit la valeur du paramètre déjà décodée.
    internal static string ExtraireValeur(string lien)
    {
        var marque = $"?{LienVerificationCourriel.Parametre}=";

        return Uri.UnescapeDataString(lien[(lien.IndexOf(marque, StringComparison.Ordinal) + marque.Length)..]);
    }
}
