using System.Linq.Expressions;
using System.Reflection;

namespace DbAgnostic.Core.Abstractions;

/// <summary>
/// Dialect implementasyonlarinin paylastigi ifade-kurma yardimcilari.
/// Provider kutuphaneleri bunu miras alir.
/// </summary>
public abstract class SqlDialectBase : ISqlDialect
{
    protected static readonly MethodInfo StringContains =
        typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;

    protected static readonly MethodInfo StringToLower =
        typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;

    public abstract DatabaseProvider Provider { get; }

    public abstract IQueryable<T> WhereContainsIgnoreCase<T>(
        IQueryable<T> source,
        Expression<Func<T, string>> selector,
        string term);

    public abstract string RowLockHintSql(string tableName);

    /// <summary>
    /// Verilen govdeyi bir predicate'e sarip Where uygular. Ifadeyi elle kurmak,
    /// Expression.Invoke kullanmaktan guvenlidir: EF her invocation ifadesini ceviremez.
    /// </summary>
    protected static IQueryable<T> Where<T>(
        IQueryable<T> source,
        Expression<Func<T, string>> selector,
        Expression body)
    {
        var predicate = Expression.Lambda<Func<T, bool>>(body, selector.Parameters[0]);
        return source.Where(predicate);
    }
}
