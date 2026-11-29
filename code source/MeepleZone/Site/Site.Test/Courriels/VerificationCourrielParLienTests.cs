using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Site.Courriels;
using Microsoft.AspNetCore.DataProtection;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Courriels;

public class VerificationCourrielParLienTests
{
    private readonly LienVerificationCourriel _lien = new(new EphemeralDataProtectionProvider());

    private readonly IDomaineCompte _domaine = A.Fake<IDomaineCompte>(options => options.Strict());

    [Theory]
    [InlineData(StatutConfirmationCourriel.Verifie)]
    [InlineData(StatutConfirmationCourriel.LienExpire)]
    [InlineData(StatutConfirmationCourriel.LienInvalide)]
    [InlineData(StatutConfirmationCourriel.CourrielDejaUtilise)]
    [InlineData(StatutConfirmationCourriel.CompteIntrouvable)]
    public async Task ConfirmerAsync_LienValide_RetourneLeStatutDuDomaine(StatutConfirmationCourriel statut)
    {
        // Arrange
        var demandeId = Guid.CreateVersion7();
        var valeur = LienVerificationCourrielTests.ExtraireValeur(_lien.Construire(new Uri("https://exemple.invalid"), demandeId));
        A.CallTo(() => _domaine.ConfirmerCourrielAsync(new ConfirmerCourrielRequete(demandeId)))
            .Returns(new ConfirmerCourrielReponse(statut));

        // Act
        var resultat = await new VerificationCourrielParLien(_lien, _domaine).ConfirmerAsync(valeur);

        // Assert
        resultat.Should().Be(statut);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("valeur-modifiee")]
    public async Task ConfirmerAsync_LienIllisible_RetourneLienInvalideSansAppelerLeDomaine(string? valeur)
    {
        // Act : le faux domaine est strict, tout appel ferait échouer le test.
        var resultat = await new VerificationCourrielParLien(_lien, _domaine).ConfirmerAsync(valeur);

        // Assert
        resultat.Should().Be(StatutConfirmationCourriel.LienInvalide);
    }
}
