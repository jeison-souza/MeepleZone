using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MeepleZone.Domaines.Compte.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AjouterDomaineCompte(this IServiceCollection services)
    {
        // Les valeurs de l'ADR 0017 s'appliquent, sauf si des paramètres ont déjà été enregistrés.
        services.TryAddSingleton(new ParametresVerificationCourriel());

        services.Scan(scan => scan
            .FromAssemblyOf<DomaineCompte>()
            .AddClasses(classes => classes.InNamespaceOf<DomaineCompte>())
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        return services;
    }
}
