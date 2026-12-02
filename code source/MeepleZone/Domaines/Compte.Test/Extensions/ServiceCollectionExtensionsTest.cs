using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Extensions;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Courriel.Contrats;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Images.Contrats;
using MeepleZone.Systeme.Interfaces;
using MeepleZone.Systeme.Interfaces.Gestionnaires;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Extensions;

public class ServiceCollectionExtensionsTest : BaseTest<ServiceCollection>
{
    private Fake<IDepotCompte> _depotCompte = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotCompte = CreerFausse<IDepotCompte>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
    }

    [Fact]
    public void AjouterDomaineCompte_EnToutTemps_RetourneAvecClassesRegistres()
    {
        // Arrange
        InstanceTest.AddSingleton<TimeProvider>(FakeTimeProvider);
        InstanceTest.AddSingleton<IDepotCompte>(_depotCompte.FakedObject);
        InstanceTest.AddSingleton<IUtilisateurCourant>(_utilisateurCourant.FakedObject);
        InstanceTest.AddSingleton<IDepotVerification>(CreerFausse<IDepotVerification>().FakedObject);
        InstanceTest.AddSingleton<ILienVerificationCourriel>(CreerFausse<ILienVerificationCourriel>().FakedObject);
        InstanceTest.AddSingleton<IRedacteurCourrielVerification>(CreerFausse<IRedacteurCourrielVerification>().FakedObject);
        InstanceTest.AddSingleton<IEnvoiCourriel>(CreerFausse<IEnvoiCourriel>().FakedObject);
        InstanceTest.AddSingleton<IDepotPhoto>(CreerFausse<IDepotPhoto>().FakedObject);
        InstanceTest.AddSingleton<ITraitementImage>(CreerFausse<ITraitementImage>().FakedObject);

        // Act
        var result = InstanceTest.AjouterDomaineCompte();

        // Assert
        using var fournisseur = result.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var portee = fournisseur.CreateScope();
        portee.ServiceProvider.GetRequiredService<IDomaineCompte>().Should().BeOfType<DomaineCompte>();
        portee.ServiceProvider.GetRequiredService<IGenerateurCodeAmitie>().Should().BeOfType<GenerateurCodeAmitie>();
        portee.ServiceProvider.GetRequiredService<ParametresVerificationCourriel>().MaximumParAdresse.Should().Be(3);
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<ConfirmerCourrielReponse, ConfirmerCourrielRequete>>().Should().BeOfType<GestionnaireRequeteConfirmerCourriel>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<DemanderVerificationCourrielReponse, DemanderVerificationCourrielRequete>>().Should().BeOfType<GestionnaireRequeteDemanderVerificationCourriel>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<EnregistrerCourrielReponse, EnregistrerCourrielRequete>>().Should().BeOfType<GestionnaireRequeteEnregistrerCourriel>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<GererConnexionReponse, GererConnexionRequete>>().Should().BeOfType<GestionnaireRequeteGererConnexion>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<IReadOnlyList<ConnexionDto>, ListerConnexionsRequete>>().Should().BeOfType<GestionnaireRequeteListerConnexions>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<LierFournisseurReponse, LierFournisseurRequete>>().Should().BeOfType<GestionnaireRequeteLierFournisseur>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<ModifierNomAffichageReponse, ModifierNomAffichageRequete>>().Should().BeOfType<GestionnaireRequeteModifierNomAffichage>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<RetirerConnexionReponse, RetirerConnexionRequete>>().Should().BeOfType<GestionnaireRequeteRetirerConnexion>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<ModifierVisibiliteReponse, ModifierVisibiliteRequete>>().Should().BeOfType<GestionnaireRequeteModifierVisibilite>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<ProfilDto?, ObtenirProfilRequete>>().Should().BeOfType<GestionnaireRequeteObtenirProfil>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<RegenererCodeAmitieReponse, RegenererCodeAmitieRequete>>().Should().BeOfType<GestionnaireRequeteRegenererCodeAmitie>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<SupprimerCompteReponse, SupprimerCompteRequete>>().Should().BeOfType<GestionnaireRequeteSupprimerCompte>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<ModifierPhotoReponse, ModifierPhotoRequete>>().Should().BeOfType<GestionnaireRequeteModifierPhoto>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<PhotoDto?, ObtenirPhotoRequete>>().Should().BeOfType<GestionnaireRequeteObtenirPhoto>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<RetirerPhotoReponse, RetirerPhotoRequete>>().Should().BeOfType<GestionnaireRequeteRetirerPhoto>();
        portee.ServiceProvider.GetRequiredService<IGestionnaireRequete<StatutVerificationConnexion, VerifierConnexionRequete>>().Should().BeOfType<GestionnaireRequeteVerifierConnexion>();
    }
}
