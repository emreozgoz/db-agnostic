using System.Linq.Expressions;
using DbAgnostic.Core.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DbAgnostic.Provider.SqlServer;

public sealed class SqlServerProviderModule : IDbProviderModule
{
    public DatabaseProvider Provider => DatabaseProvider.SqlServer;

    public ISqlDialect Dialect { get; } = new SqlServerDialect();

    public void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString)
        => options.UseSqlServer(connectionString, sql =>
        {
            sql.MigrationsAssembly(typeof(SqlServerProviderModule).Assembly.GetName().Name);
            sql.EnableRetryOnFailure(3);
        });
}

/// <summary>
/// SQL Server'in varsayilan collation'i harf duyarsizdir, dolayisiyla duz
/// string.Contains yeterli. Bonus: EF, Contains'i cevirirken jokerleri
/// kendisi escape eder -- elle LIKE kalibi kurmaktan daha guvenlidir.
/// </summary>
public sealed class SqlServerDialect : SqlDialectBase
{
    public override DatabaseProvider Provider => DatabaseProvider.SqlServer;

    public override IQueryable<T> WhereContainsIgnoreCase<T>(
        IQueryable<T> source, Expression<Func<T, string>> selector, string term)
    {
        var body = Expression.Call(selector.Body, StringContains, Expression.Constant(term));
        return Where(source, selector, body);
    }

    public override string RowLockHintSql(string tableName)
        => $"SELECT * FROM {tableName} WITH (UPDLOCK, ROWLOCK) WHERE Id = {{0}}";
}

public static class SqlServerProviderRegistration
{
    public static IServiceCollection UseSqlServer(this IServiceCollection services)
    {
        services.AddSingleton<IDbProviderModule, SqlServerProviderModule>();
        return services;
    }
}
