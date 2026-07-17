using DbAgnostic.Core.Abstractions;
using DbAgnostic.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace DbAgnostic.Core.Persistence;

/// <summary>
/// Provider modulu disaridan enjekte edilir. Boylece bu sinif "hangi
/// veritabanindayim?" sorusunu hic sormaz: providera ozel model duzeltmelerini
/// modulden ister ve gerisini bilmez.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options, IDbProviderModule providerModule)
    : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Eskiden burada "if (Database.IsSqlite())" vardi. Artik yok:
        // duzeltmeyi provider'in kendi kutuphanesi getiriyor.
        providerModule.ApplyModelCustomizations(modelBuilder);

        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Tek noktadan tip kararlari: her decimal ayni precision/scale ile,
        // her string varsayilan olarak sinirli uzunlukta gider. Boylece
        // "PostgreSQL'de sinirsiz numeric, SQL Server'da decimal(18,2)" farki olusmaz.
        builder.Properties<decimal>().HavePrecision(18, 2);
        builder.Properties<string>().HaveMaxLength(200);

        base.ConfigureConventions(builder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Order>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.ConcurrencyStamp = Guid.CreateVersion7();
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
