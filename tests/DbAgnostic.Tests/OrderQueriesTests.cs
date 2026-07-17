using DbAgnostic.Core.Abstractions;
using DbAgnostic.Core.Domain;
using DbAgnostic.Core.Features;
using DbAgnostic.Core.Persistence;
using DbAgnostic.Provider.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace DbAgnostic.Tests;

/// <summary>
/// SQLite (in-memory) uzerinde hizli geri bildirim. Bu testler modelin
/// SQLite'a MAP EDILEBILDIGINI dogrular; PostgreSQL/SQL Server davranisini
/// KANITLAMAZ. Onun icin README'deki Testcontainers adimina bakin.
/// </summary>
public class OrderQueriesTests : IAsyncLifetime
{
    private readonly IDbProviderModule _module = new SqliteProviderModule();
    private SqliteConnection _connection = null!;
    private AppDbContext _db = null!;
    private OrderQueries _queries = null!;

    public async Task InitializeAsync()
    {
        // Baglanti acik kaldigi surece in-memory veritabani yasar.
        _connection = new SqliteConnection("Filename=:memory:");
        await _connection.OpenAsync();

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlite(_connection);

        // Uygulamadaki ile ayni modulu kullaniyoruz: SQLite'a ozel
        // DateTimeOffset donusturucusu de dahil, davranis birebir ayni.
        _db = new AppDbContext(optionsBuilder.Options, _module);
        await _db.Database.EnsureCreatedAsync();

        _queries = new OrderQueries(_db, _module.Dialect);
    }

    public async Task DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Fact]
    public async Task SearchAsync_harf_duyarsiz_eslesir()
    {
        await SeedAsync("ACME-001");
        await SeedAsync("GLOBEX-002");

        var result = await _queries.SearchAsync("acme", page: 1, pageSize: 10);

        result.Count.ShouldBe(1);
        result[0].CustomerCode.ShouldBe("ACME-001");
    }

    [Fact]
    public async Task SearchAsync_toplami_veritabaninda_hesaplar()
    {
        await SeedAsync("ACME-001");

        var result = await _queries.SearchAsync(null, page: 1, pageSize: 10);

        result.Single().Total.ShouldBe(389.30m);
    }

    [Fact]
    public async Task SearchAsync_joker_karakterleri_duz_metin_sayar()
    {
        await SeedAsync("ACME-001");

        // Escape edilmeseydi "%" tum kayitlari dondururdu.
        var result = await _queries.SearchAsync("%", page: 1, pageSize: 10);

        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task ConcurrencyStamp_her_kayitta_yenilenir()
    {
        var order = await SeedAsync("ACME-001");
        var ilkStamp = order.ConcurrencyStamp;

        order.Submit();
        await _db.SaveChangesAsync();

        order.ConcurrencyStamp.ShouldNotBe(ilkStamp);
    }

    [Fact]
    public async Task PlacedAt_UTC_olarak_geri_okunur()
    {
        var placedAt = new DateTimeOffset(2026, 3, 1, 9, 30, 0, TimeSpan.FromHours(3));
        var order = new Order("ACME-001", "TRY", placedAt);
        order.AddLine("SKU-1", 1, 10m);
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var okunan = await _db.Orders.SingleAsync();

        okunan.PlacedAt.ToUniversalTime().ShouldBe(placedAt.ToUniversalTime());
    }

    /// <summary>
    /// Bu test, yaziyi yazarken gercekten aldigim hatanin nobetcisi:
    /// SQLite, DateTimeOffset iceren ORDER BY'i ceviremez. Modulun taktigi
    /// value converter olmasa burasi NotSupportedException atardi.
    /// </summary>
    [Fact]
    public async Task Siralama_veritabaninda_yapilir_ve_dogru_sirada_doner()
    {
        var eski = new Order("ACME-001", "TRY", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        eski.AddLine("SKU-1", 1, 10m);
        var yeni = new Order("ACME-002", "TRY", new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
        yeni.AddLine("SKU-1", 1, 10m);

        _db.Orders.AddRange(eski, yeni);
        await _db.SaveChangesAsync();

        var result = await _queries.SearchAsync(null, page: 1, pageSize: 10);

        result.Select(r => r.CustomerCode).ShouldBe(["ACME-002", "ACME-001"]);
    }

    private async Task<Order> SeedAsync(string customerCode)
    {
        var order = new Order(customerCode, "TRY", DateTimeOffset.UtcNow);
        order.AddLine("SKU-1", 2, 149.90m);
        order.AddLine("SKU-2", 1, 89.50m);

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return order;
    }
}
