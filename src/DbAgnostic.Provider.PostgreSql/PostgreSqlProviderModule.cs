using System.Linq.Expressions;
using System.Reflection;
using DbAgnostic.Core.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DbAgnostic.Provider.PostgreSql;

public sealed class PostgreSqlProviderModule : IDbProviderModule
{
    public DatabaseProvider Provider => DatabaseProvider.PostgreSql;

    public ISqlDialect Dialect { get; } = new PostgreSqlDialect();

    public void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString)
        => options.UseNpgsql(connectionString, npgsql =>
        {
            // Migration'lar uretildikleri providera ozeldir (icinde
            // "character varying(32)" gibi somut tipler vardir). Bu yuzden
            // her provider kendi migration assembly'sini tasir.
            npgsql.MigrationsAssembly(typeof(PostgreSqlProviderModule).Assembly.GetName().Name);
            npgsql.EnableRetryOnFailure(3);
        });

    // PostgreSQL icin model duzeltmesi gerekmiyor: varsayilan implementasyon bos kaliyor.
}

/// <summary>
/// PostgreSQL varsayilan olarak harf duyarlidir, bu yuzden ILIKE gerekir.
/// ILIKE ham bir kalip aldigindan kullanici girdisindeki jokerleri KENDIMIZ
/// escape etmek zorundayiz -- aksi halde "%" aramasi tum tabloyu doner.
/// </summary>
public sealed class PostgreSqlDialect : SqlDialectBase
{
    private const string EscapeChar = @"\";

    private static readonly MethodInfo ILikeMethod =
        typeof(NpgsqlDbFunctionsExtensions).GetMethod(
            nameof(NpgsqlDbFunctionsExtensions.ILike),
            [typeof(DbFunctions), typeof(string), typeof(string), typeof(string)])!;

    public override DatabaseProvider Provider => DatabaseProvider.PostgreSql;

    public override IQueryable<T> WhereContainsIgnoreCase<T>(
        IQueryable<T> source, Expression<Func<T, string>> selector, string term)
    {
        var pattern = $"%{Escape(term)}%";

        var body = Expression.Call(
            ILikeMethod,
            Expression.Constant(EF.Functions),
            selector.Body,
            Expression.Constant(pattern),
            Expression.Constant(EscapeChar));

        return Where(source, selector, body);
    }

    private static string Escape(string term) => term
        .Replace(EscapeChar, EscapeChar + EscapeChar)
        .Replace("%", EscapeChar + "%")
        .Replace("_", EscapeChar + "_");

    public override string RowLockHintSql(string tableName)
        => $"SELECT * FROM {tableName} WHERE id = {{0}} FOR UPDATE";
}

public static class PostgreSqlProviderRegistration
{
    /// <summary>API'nin tek satirlik tercihi: builder.Services.UsePostgreSql();</summary>
    public static IServiceCollection UsePostgreSql(this IServiceCollection services)
    {
        services.AddSingleton<IDbProviderModule, PostgreSqlProviderModule>();
        return services;
    }
}
