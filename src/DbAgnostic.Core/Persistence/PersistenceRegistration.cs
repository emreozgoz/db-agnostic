using DbAgnostic.Core.Abstractions;
using DbAgnostic.Core.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DbAgnostic.Core.Persistence;

public static class PersistenceRegistration
{
    /// <summary>
    /// Core tarafinin kaydi. Hangi providerin kullanildigini BILMEZ; modulu
    /// container'dan cozer. Bu yuzden UseXxx() cagrisinin bundan once veya
    /// sonra yapilmasi fark etmez.
    /// </summary>
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddSingleton<ISqlDialect>(sp =>
            sp.GetRequiredService<IDbProviderModule>().Dialect);

        services.AddDbContext<AppDbContext>((sp, options) =>
        {
            var module = sp.GetRequiredService<IDbProviderModule>()
                ?? throw new InvalidOperationException(
                    "Bir provider modulu kayitli degil. AddPersistence(...) cagrisindan " +
                    "sonra UsePostgreSql() / UseSqlServer() / UseSqlite() cagirin.");

            module.ConfigureDbContext(options, connectionString);
        });

        services.AddScoped<OrderQueries>();

        return services;
    }
}
