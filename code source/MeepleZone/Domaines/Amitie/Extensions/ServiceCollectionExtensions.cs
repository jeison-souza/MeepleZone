using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MeepleZone.Domaines.Amitie.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AjouterDomaineAmitie(this IServiceCollection services)
    {
        // Les valeurs du schéma s'appliquent, sauf si des paramètres ont déjà été enregistrés.
        services.TryAddSingleton(new ParametresAmitie());

        services.Scan(scan => scan
            .FromAssemblyOf<DomaineAmitie>()
            .AddClasses(classes => classes.InNamespaceOf<DomaineAmitie>())
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        return services;
    }
}
