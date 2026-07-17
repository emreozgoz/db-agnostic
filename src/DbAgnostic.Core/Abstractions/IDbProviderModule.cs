using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace DbAgnostic.Core.Abstractions;

public enum DatabaseProvider
{
    PostgreSql,
    SqlServer,
    Sqlite
}

/// <summary>
/// Bir veritabani providerinin uygulamaya takilma noktasi. Her provider
/// kutuphanesi bunu BIR kez implemente eder; Core tarafi yalnizca bu
/// arayuzu tanir, arkasindaki paketi (Npgsql, SqlServer...) hic gormez.
///
/// Yeni bir veritabani destegi eklemek = yeni bir class library + bu arayuzun
/// bir implementasyonu. Core'da ve API'de tek satir degismez.
/// </summary>
public interface IDbProviderModule
{
    DatabaseProvider Provider { get; }

    /// <summary>EF Core'un ifade edemedigi, gercekten farklilasan davranislar.</summary>
    ISqlDialect Dialect { get; }

    /// <summary>UseNpgsql / UseSqlServer / UseSqlite cagrisinin yapildigi yer.</summary>
    void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString);

    /// <summary>
    /// Providera ozel model/eslemem duzeltmeleri. Cogu provider icin gereksizdir,
    /// o yuzden varsayilan implementasyon bos. Ornegin SQLite, DateTimeOffset
    /// alanlari icin burada bir value converter takar.
    /// </summary>
    void ApplyModelCustomizations(ModelBuilder modelBuilder) { }
}

/// <summary>
/// Kural: uygulama kodu "hangi veritabanindayim?" diye SORMAZ; ihtiyaci olan
/// davranisi buradan ister.
/// </summary>
public interface ISqlDialect
{
    DatabaseProvider Provider { get; }

    /// <summary>Buyuk/kucuk harf duyarsiz "icerir" aramasi.</summary>
    IQueryable<T> WhereContainsIgnoreCase<T>(
        IQueryable<T> source,
        Expression<Func<T, string>> selector,
        string term);

    /// <summary>
    /// Satir kilitleyerek okuma (SELECT ... FOR UPDATE / WITH (UPDLOCK)).
    /// Sozdizimi providerlar arasinda ortak degildir.
    /// </summary>
    string RowLockHintSql(string tableName);
}
