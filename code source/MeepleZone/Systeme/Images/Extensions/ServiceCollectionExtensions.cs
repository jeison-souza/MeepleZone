using MeepleZone.Systeme.Images.Contrats;
using Microsoft.Extensions.DependencyInjection;

namespace MeepleZone.Systeme.Images.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>Inscrit le traitement des images (ADR 0020).</summary>
    public static IServiceCollection AjouterTraitementImages(this IServiceCollection services)
    {
        services.AddSingleton<ITraitementImage, TraitementImageSkia>();

        return services;
    }
}
