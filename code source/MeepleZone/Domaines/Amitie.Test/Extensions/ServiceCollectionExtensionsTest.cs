using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Amitie.Contrats.Modeles;
using MeepleZone.Domaines.Amitie.Extensions;
using MeepleZone.Domaines.Amitie.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using Microsoft.Extensions.DependencyInjection;
using System;
using Xunit;

namespace MeepleZone.Domaines.Amitie.Test.Extensions;

public class ServiceCollectionExtensionsTest : BaseTest<ServiceCollection>
{
    private Fake<IDepotAmitie> _depotAmitie = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotAmitie = CreerFausse<IDepotAmitie>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
    }

    [Fact]
    public void AjouterDomaineAmitie_EnToutTemps_RetourneAvecClassesRegistres()
    {
        // Arrange
        InstanceTest.AddSingleton<TimeProvider>(FakeTimeProvider);
        InstanceTest.AddSingleton<IDepotAmitie>(_depotAmitie.FakedObject);
        InstanceTest.AddSingleton<IUtilisateurCourant>(_utilisateurCourant.FakedObject);
        InstanceTest.AddSingleton(CreerFausse<IRedacteurCourrielAmitie>().FakedObject);
        InstanceTest.AddSingleton(CreerFausse<ILiensAmitie>().FakedObject);
        InstanceTest.AddSingleton(CreerFausse<IEnvoiCourriel>().FakedObject);

        // Act
        var result = InstanceTest.AjouterDomaineAmitie();

        // Assert
        using var fournisseur = result.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var portee = fournisseur.CreateScope();
        var services = portee.ServiceProvider;
        services.GetRequiredService<IDomaineAmitie>().Should().BeOfType<DomaineAmitie>();
        services.GetRequiredService<IEnvoiDemande>().Should().BeOfType<EnvoiDemande>();
        services.GetRequiredService<ParametresAmitie>().LimiteDemandesEnvoyees.Should().Be(5);
        services.GetRequiredService<IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCodeRequete>>().Should().BeOfType<GestionnaireRequeteEnvoyerDemandeParCode>();
        services.GetRequiredService<IGestionnaireRequete<EnvoyerDemandeReponse, EnvoyerDemandeParCourrielRequete>>().Should().BeOfType<GestionnaireRequeteEnvoyerDemandeParCourriel>();
        services.GetRequiredService<IGestionnaireRequete<ListerDemandesRecuesReponse, ListerDemandesRecuesRequete>>().Should().BeOfType<GestionnaireRequeteListerDemandesRecues>();
        services.GetRequiredService<IGestionnaireRequete<ListerDemandesEnvoyeesReponse, ListerDemandesEnvoyeesRequete>>().Should().BeOfType<GestionnaireRequeteListerDemandesEnvoyees>();
        services.GetRequiredService<IGestionnaireRequete<TraiterDemandeReponse, AccepterDemandeRequete>>().Should().BeOfType<GestionnaireRequeteAccepterDemande>();
        services.GetRequiredService<IGestionnaireRequete<TraiterDemandeReponse, RejeterDemandeRequete>>().Should().BeOfType<GestionnaireRequeteRejeterDemande>();
        services.GetRequiredService<IGestionnaireRequete<TraiterDemandeReponse, IgnorerDemandeRequete>>().Should().BeOfType<GestionnaireRequeteIgnorerDemande>();
        services.GetRequiredService<IGestionnaireRequete<AnnulerDemandeReponse, AnnulerDemandeRequete>>().Should().BeOfType<GestionnaireRequeteAnnulerDemande>();
        services.GetRequiredService<IGestionnaireRequete<ListerAmisReponse, ListerAmisRequete>>().Should().BeOfType<GestionnaireRequeteListerAmis>();
        services.GetRequiredService<IGestionnaireRequete<RetirerAmiReponse, RetirerAmiRequete>>().Should().BeOfType<GestionnaireRequeteRetirerAmi>();
    }

    [Fact]
    public void AjouterDomaineAmitie_ParametresDejaEnregistres_LesConserver()
    {
        // Arrange
        InstanceTest.AddSingleton(new ParametresAmitie { LimiteDemandesEnvoyees = 12 });

        // Act
        var result = InstanceTest.AjouterDomaineAmitie();

        // Assert
        using var fournisseur = result.BuildServiceProvider();
        fournisseur.GetRequiredService<ParametresAmitie>().LimiteDemandesEnvoyees.Should().Be(12);
    }
}
