using FluentAssertions;
using MeepleZone.Systeme.Depots.Modeles;
using System;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test;

public class RattachementDemandesTests
{
    private static readonly Guid MoiId = Guid.Parse("019a0000-0000-7000-8000-000000000001");

    private static readonly Guid AutreId = Guid.Parse("019a0000-0000-7000-8000-000000000002");

    private static readonly Guid DemandeId = Guid.Parse("019a0000-0000-7000-8000-00000000000d");

    [Fact]
    public void Decider_DemandeDUnePersonneSansLien_LaRattacher()
    {
        // Act
        var decision = RattachementDemandes.Decider(Contexte(AutreId, [], []));

        // Assert
        decision.ARattacher.Should().Equal(DemandeId);
        decision.ASupprimer.Should().BeEmpty();
    }

    [Fact]
    public void Decider_DemandeVenantDeCeCompte_LaSupprimer()
    {
        // Act
        var decision = RattachementDemandes.Decider(Contexte(MoiId, [], []));

        // Assert
        decision.ARattacher.Should().BeEmpty();
        decision.ASupprimer.Should().Equal(DemandeId);
    }

    [Fact]
    public void Decider_DemandeDUneDemandeurDejaRattache_LaSupprimer()
    {
        // Act
        var decision = RattachementDemandes.Decider(Contexte(AutreId, [AutreId], []));

        // Assert
        decision.ARattacher.Should().BeEmpty();
        decision.ASupprimer.Should().Equal(DemandeId);
    }

    [Fact]
    public void Decider_DemandeDUnAmi_LaSupprimer()
    {
        // Act
        var decision = RattachementDemandes.Decider(Contexte(AutreId, [], [AutreId]));

        // Assert
        decision.ARattacher.Should().BeEmpty();
        decision.ASupprimer.Should().Equal(DemandeId);
    }

    [Fact]
    public void Decider_PlusieursDemandes_TraiterChacune()
    {
        // Arrange
        var utile = new DemandeNonRattachee(Guid.NewGuid(), Guid.NewGuid());
        var dUnAmi = new DemandeNonRattachee(Guid.NewGuid(), AutreId);

        // Act
        var decision = RattachementDemandes.Decider(new ContexteRattachement(MoiId, [utile, dUnAmi], [], [AutreId]));

        // Assert
        decision.ARattacher.Should().Equal(utile.Id);
        decision.ASupprimer.Should().Equal(dUnAmi.Id);
    }

    private static ContexteRattachement Contexte(Guid demandeurId, Guid[] dejaRattaches, Guid[] amis)
    {
        return new ContexteRattachement(MoiId, [new DemandeNonRattachee(DemandeId, demandeurId)], dejaRattaches, amis);
    }
}
