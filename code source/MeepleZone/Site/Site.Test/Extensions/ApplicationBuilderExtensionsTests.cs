using FluentAssertions;
using MeepleZone.Site.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace MeepleZone.Site.Test.Extensions;

public class ApplicationBuilderExtensionsTests
{
    [Fact]
    public async Task UtiliserEnTetesSecurite_AuMomentDeLEnvoi_PoseLesDeuxEnTetes()
    {
        // Arrange
        var reponse = new ReponseAvecRappels();

        // Act
        await ExecuterAsync(reponse);
        await reponse.CommencerAsync();

        // Assert
        reponse.Headers.XContentTypeOptions.ToString().Should().Be("nosniff");
        reponse.Headers["Referrer-Policy"].ToString().Should().Be("strict-origin-when-cross-origin");
    }

    [Fact]
    public async Task UtiliserEnTetesSecurite_ReponseEffaceeAvantLEnvoi_PoseQuandMemeLesEnTetes()
    {
        // Arrange
        var reponse = new ReponseAvecRappels();

        // Act : la page d'erreur efface les en-têtes déjà posés avant de répondre.
        await ExecuterAsync(reponse);
        reponse.Headers.Clear();
        await reponse.CommencerAsync();

        // Assert
        reponse.Headers.XContentTypeOptions.ToString().Should().Be("nosniff");
    }

    private static async Task ExecuterAsync(ReponseAvecRappels reponse)
    {
        var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
        app.UtiliserEnTetesSecurite();
        app.Run(_ => Task.CompletedTask);

        var fonctionnalites = new FeatureCollection();
        fonctionnalites.Set<IHttpRequestFeature>(new HttpRequestFeature());
        fonctionnalites.Set<IHttpResponseFeature>(reponse);

        await app.Build()(new DefaultHttpContext(fonctionnalites));
    }

    // DefaultHttpContext n'exécute pas les rappels OnStarting : cette réponse les garde pour les exécuter à la demande.
    private sealed class ReponseAvecRappels : HttpResponseFeature
    {
        private readonly List<(Func<object, Task> Rappel, object Etat)> rappels = [];

        public override void OnStarting(Func<object, Task> callback, object state)
        {
            rappels.Add((callback, state));
        }

        public async Task CommencerAsync()
        {
            foreach (var (rappel, etat) in rappels)
            {
                await rappel(etat);
            }
        }
    }
}
