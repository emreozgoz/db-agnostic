using DbAgnostic.Core.Abstractions;
using DbAgnostic.Core.Domain;
using DbAgnostic.Core.Features;
using DbAgnostic.Core.Persistence;
using DbAgnostic.Provider.PostgreSql;
using DbAgnostic.Provider.Sqlite;
using DbAgnostic.Provider.SqlServer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default ayarlanmali.");

// Core'un kaydi: hangi veritabani oldugunu bilmez.
builder.Services.AddPersistence(connectionString);

// --- Provider tercihi: uygulamada veritabanini bilen TEK yer ---
//
// Burada iki secenek var:
//
// 1) Calisma zamani secimi (asagidaki switch). Ayni binary her musteride
//    farkli veritabani ile calisir; on-premise dagitimlarda pratiktir.
//
// 2) Derleme zamani secimi. .csproj'dan yalnizca bir provider'i referansla
//    ve tek satir yaz:  builder.Services.UsePostgreSql();
//    Kullanmadiginiz surucu binary'ye hic girmez.
//
var provider = builder.Configuration.GetValue<DatabaseProvider?>("Database:Provider")
    ?? throw new InvalidOperationException(
        "Database:Provider ayarlanmali (PostgreSql | SqlServer | Sqlite).");

switch (provider)
{
    case DatabaseProvider.PostgreSql:
        builder.Services.UsePostgreSql();
        break;

    case DatabaseProvider.SqlServer:
        builder.Services.UseSqlServer();
        break;

    case DatabaseProvider.Sqlite:
        builder.Services.UseSqlite();
        break;

    default:
        throw new NotSupportedException($"Desteklenmeyen provider: {provider}");
}

var app = builder.Build();

// Demo amacli: semayi olustur ve ornek veri yaz. Gercek hayatta migration kullanin.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();

    if (!await db.Orders.AnyAsync())
    {
        var order = new Order("ACME-001", "TRY", DateTimeOffset.UtcNow);
        order.AddLine("SKU-1", 2, 149.90m);
        order.AddLine("SKU-2", 1, 89.50m);
        order.Submit();

        db.Orders.Add(order);
        await db.SaveChangesAsync();
    }
}

app.MapGet("/", (IDbProviderModule module) => new { provider = module.Provider.ToString() });

app.MapGet("/orders", async (OrderQueries queries, string? q, int page = 1, int pageSize = 20)
    => await queries.SearchAsync(q, page, pageSize));

app.MapGet("/orders/{id:guid}", async (OrderQueries queries, Guid id) =>
{
    var order = await queries.GetWithLinesAsync(id);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

app.Run();
