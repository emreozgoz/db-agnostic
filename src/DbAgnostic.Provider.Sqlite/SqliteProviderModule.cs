using System.Linq.Expressions;
using DbAgnostic.Core.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;

namespace DbAgnostic.Provider.Sqlite;

public sealed class SqliteProviderModule : IDbProviderModule
{
    private static readonly ValueConverter<DateTimeOffset, long> DateTimeOffsetToTicks =
        new(v => v.UtcTicks, v => new DateTimeOffset(v, TimeSpan.Zero));

    public DatabaseProvider Provider => DatabaseProvider.Sqlite;

    public ISqlDialect Dialect { get; } = new SqliteDialect();

    public void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString)
        => options.UseSqlite(connectionString, sqlite =>
            sqlite.MigrationsAssembly(typeof(SqliteProviderModule).Assembly.GetName().Name));

    /// <summary>
    /// SQLite'in gercek bir tarih tipi yoktur ve EF, DateTimeOffset iceren
    /// ORDER BY'i ceviremez ("SQLite does not support expressions of type
    /// 'DateTimeOffset' in ORDER BY clauses"). Cozum: bu alanlari UTC tick'i
    /// olarak long sakla. Tick'ler kronolojik siralandigi icin ORDER BY dogru
    /// calisir, siralama veritabaninda kalir.
    ///
    /// Onemli olan nerede durdugu: bu duzeltme SQLite'in KENDI kutuphanesinde.
    /// Core bunu bilmiyor, PostgreSQL ve SQL Server hic etkilenmiyor.
    /// </summary>
    public void ApplyModelCustomizations(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTimeOffset) ||
                    property.ClrType == typeof(DateTimeOffset?))
                {
                    property.SetValueConverter(DateTimeOffsetToTicks);
                }
            }
        }
    }
}

/// <summary>
/// SQLite'ta Contains -> instr() olarak cevrilir ve harf DUYARLIDIR.
/// O yuzden iki tarafi da LOWER() ile esitliyoruz.
/// </summary>
public sealed class SqliteDialect : SqlDialectBase
{
    public override DatabaseProvider Provider => DatabaseProvider.Sqlite;

    public override IQueryable<T> WhereContainsIgnoreCase<T>(
        IQueryable<T> source, Expression<Func<T, string>> selector, string term)
    {
        var loweredColumn = Expression.Call(selector.Body, StringToLower);
        var body = Expression.Call(loweredColumn, StringContains, Expression.Constant(term.ToLower()));
        return Where(source, selector, body);
    }

    public override string RowLockHintSql(string tableName)
        // SQLite'ta satir kilidi yoktur; yazan islem tum veritabanini kilitler.
        => $"SELECT * FROM {tableName} WHERE Id = {{0}}";
}

public static class SqliteProviderRegistration
{
    public static IServiceCollection UseSqlite(this IServiceCollection services)
    {
        services.AddSingleton<IDbProviderModule, SqliteProviderModule>();
        return services;
    }
}
