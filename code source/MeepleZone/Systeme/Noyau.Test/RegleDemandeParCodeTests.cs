using FluentAssertions;
using MeepleZone.Systeme.Entites;
using System;
using Xunit;

namespace MeepleZone.Systeme.Noyau.Test;

// La règle vient de l'ADR 0019; les valeurs des colonnes, du schéma publié.
public class RegleDemandeParCodeTests
{
    [Theory]
    [InlineData("ABCDEFGH", "en_attente", true)]
    [InlineData("ABCDEFGH", "ignoree", true)]
    [InlineData("ABCDEFGH", "rejetee", false)]
    [InlineData(null, "en_attente", false)]
    [InlineData(null, "ignoree", false)]
    [InlineData(null, "rejetee", false)]
    [InlineData("ABCDEFGH", "annulee", false)]
    [InlineData(null, "annulee", false)]
    public void MontreLaPersonne_SelonLaSaisieEtLeStatut_NeMontrerQueLesDemandesParCodeEnAttente(
        string? code, string statut, bool attendu)
    {
        // Arrange
        var demande = new DemandeAmitie
        {
            DestinataireId = Guid.NewGuid(),
            CodeDestinataire = code,
            CourrielDestinataire = code == null ? "ami@exemple.ca" : null,
            Statut = statut,
        };

        // Act
        var result = RegleDemandeParCode.MontreLaPersonne(demande);

        // Assert
        result.Should().Be(attendu);
    }

    [Fact]
    public void MontreLaPersonne_DemandeNulle_LeverUneException()
    {
        // Act
        var action = () => RegleDemandeParCode.MontreLaPersonne(null!);

        // Assert
        action.Should().Throw<ArgumentNullException>();
    }
}
