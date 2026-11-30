using FakeItEasy;
using FluentAssertions;
using MeepleZone.Domaines.Compte.Contrats.Enums;
using MeepleZone.Domaines.Compte.Contrats.Modeles;
using MeepleZone.Domaines.Compte.Gestionnaires;
using MeepleZone.Systeme.BaseTest;
using MeepleZone.Systeme.Depots;
using MeepleZone.Systeme.Depots.Enums;
using MeepleZone.Systeme.Interfaces;
using System;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Domaines.Compte.Test.Gestionnaires;

public class GestionnaireRequeteRetirerPhotoTest : BaseTest<GestionnaireRequeteRetirerPhoto>
{
    private static readonly Guid MoiId = Guid.Parse("019a0000-0000-7000-8000-00000000000a");

    private Fake<IDepotPhoto> _depotPhoto = null!;

    private Fake<IUtilisateurCourant> _utilisateurCourant = null!;

    public override void InitialiserDependence()
    {
        base.InitialiserDependence();
        _depotPhoto = CreerFausse<IDepotPhoto>();
        _utilisateurCourant = CreerFausse<IUtilisateurCourant>();
        _utilisateurCourant.CallsTo(x => x.Id).Returns(MoiId);
    }

    [Theory]
    [InlineData(ResultatSuppressionPhoto.Supprimee, StatutRetraitPhoto.Retiree)]
    [InlineData(ResultatSuppressionPhoto.AucunePhoto, StatutRetraitPhoto.AucunePhoto)]
    [InlineData(ResultatSuppressionPhoto.Introuvable, StatutRetraitPhoto.CompteIntrouvable)]
    [InlineData(ResultatSuppressionPhoto.Conflit, StatutRetraitPhoto.Conflit)]
    public async Task TraiterAsync_EnToutTemps_RetirerLaPhotoDeLaPersonneConnectee(
        ResultatSuppressionPhoto resultat, StatutRetraitPhoto attendu)
    {
        // Arrange
        _depotPhoto.CallsTo(x => x.SupprimerPhotoAsync(MoiId)).Returns(resultat);

        // Act
        var result = await InstanceTest.TraiterAsync(new RetirerPhotoRequete());

        // Assert
        result.Should().Be(new RetirerPhotoReponse(attendu));
    }
}
