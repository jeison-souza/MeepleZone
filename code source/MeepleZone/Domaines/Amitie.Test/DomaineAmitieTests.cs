using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Amitie.Test;

public class DomaineAmitieTests : BaseTest<DomaineAmitie>
{
    private Fake<IGestionnaireRequete<TraiterDemandeReponse, AccepterDemandeRequete>> _accepter = null!;

    private Fake<IGestionnaireRequete<AnnulerDemandeReponse, AnnulerDemandeRequete>> _annuler = null!;

    private Fake<IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCodeRequete>> _envoyerParCode = null!;

    private Fake<IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCourrielRequete>> _envoyerParCourriel = null!;

    private Fake<IGestionnaireRequete<TraiterDemandeReponse, IgnorerDemandeRequete>> _ignorer = null!;

    private Fake<IGestionnaireRequete<ListerAmisReponse, ListerAmisRequete>> _listerAmis = null!;

    private Fake<IGestionnaireRequete<ListerDemandesEnvoyeesReponse, ListerDemandesEnvoyeesRequete>> _listerEnvoyees = null!;

    private Fake<IGestionnaireRequete<ListerDemandesRecuesReponse, ListerDemandesRecuesRequete>> _listerRecues = null!;

    private Fake<IGestionnaireRequete<TraiterDemandeReponse, RejeterDemandeRequete>> _rejeter = null!;

    private Fake<IGestionnaireRequete<RetirerAmiReponse, RetirerAmiRequete>> _retirer = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _accepter = CreerFausse<IGestionnaireRequete<TraiterDemandeReponse, AccepterDemandeRequete>>();
        _annuler = CreerFausse<IGestionnaireRequete<AnnulerDemandeReponse, AnnulerDemandeRequete>>();
        _envoyerParCode = CreerFausse<IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCodeRequete>>();
        _envoyerParCourriel = CreerFausse<IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCourrielRequete>>();
        _ignorer = CreerFausse<IGestionnaireRequete<TraiterDemandeReponse, IgnorerDemandeRequete>>();
        _listerAmis = CreerFausse<IGestionnaireRequete<ListerAmisReponse, ListerAmisRequete>>();
        _listerEnvoyees = CreerFausse<IGestionnaireRequete<ListerDemandesEnvoyeesReponse, ListerDemandesEnvoyeesRequete>>();
        _listerRecues = CreerFausse<IGestionnaireRequete<ListerDemandesRecuesReponse, ListerDemandesRecuesRequete>>();
        _rejeter = CreerFausse<IGestionnaireRequete<TraiterDemandeReponse, RejeterDemandeRequete>>();
        _retirer = CreerFausse<IGestionnaireRequete<RetirerAmiReponse, RetirerAmiRequete>>();
    }

    [Fact]
    public Task AccepterDemandeAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_accepter, InstanceTest.AccepterDemandeAsync);
    }

    [Fact]
    public Task AnnulerDemandeAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_annuler, InstanceTest.AnnulerDemandeAsync);
    }

    [Fact]
    public Task EnvoyerDemandeParCodeAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_envoyerParCode, InstanceTest.EnvoyerDemandeParCodeAsync);
    }

    [Fact]
    public Task EnvoyerDemandeParCourrielAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_envoyerParCourriel, InstanceTest.EnvoyerDemandeParCourrielAsync);
    }

    [Fact]
    public Task IgnorerDemandeAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_ignorer, InstanceTest.IgnorerDemandeAsync);
    }

    [Fact]
    public Task ListerAmisAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_listerAmis, InstanceTest.ListerAmisAsync);
    }

    [Fact]
    public Task ListerDemandesEnvoyeesAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_listerEnvoyees, InstanceTest.ListerDemandesEnvoyeesAsync);
    }

    [Fact]
    public Task ListerDemandesRecuesAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_listerRecues, InstanceTest.ListerDemandesRecuesAsync);
    }

    [Fact]
    public Task RejeterDemandeAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_rejeter, InstanceTest.RejeterDemandeAsync);
    }

    [Fact]
    public Task RetirerAmiAsync_EnToutTemps_DeleguerAuGestionnaire()
    {
        return VerifierDelegation(_retirer, InstanceTest.RetirerAmiAsync);
    }

    private async Task VerifierDelegation<TReponse, TRequete>(
        Fake<IGestionnaireRequete<TReponse, TRequete>> gestionnaire,
        Func<TRequete, Task<TReponse>> operation)
        where TReponse : class
    {
        // Arrange
        var requete = CreerFixture<TRequete>();
        var reponseAttendue = CreerFixture<TReponse>();
        gestionnaire.CallsTo(g => g.TraiterAsync(requete)).Returns(reponseAttendue);

        // Act
        var result = await operation(requete);

        // Assert
        result.Should().BeSameAs(reponseAttendue);
        gestionnaire.CallsTo(g => g.TraiterAsync(requete)).MustHaveHappenedOnceExactly();
    }
}
