using DbAgnostic.Core.Abstractions;
using DbAgnostic.Core.Domain;
using DbAgnostic.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DbAgnostic.Core.Features;

public record OrderSummary(Guid Id, string CustomerCode, decimal Total, DateTimeOffset PlacedAt);

/// <summary>
/// Uygulama katmani. Dikkat: burada ne "Npgsql" ne "SqlServer" gecmiyor,
/// ne de bir Database.IsNpgsql() dallanmasi var. Fark gerektiren tek davranis
/// (harf duyarsiz arama) ISqlDialect'ten isteniyor.
/// </summary>
public class OrderQueries(AppDbContext db, ISqlDialect dialect)
{
    public async Task<List<OrderSummary>> SearchAsync(
        string? customerTerm,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        IQueryable<Order> query = db.Orders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(customerTerm))
            query = dialect.WhereContainsIgnoreCase(query, o => o.CustomerCode, customerTerm);

        return await query
            // Sayfalamada deterministik siralama sart: ikinci bir tie-breaker
            // olmadan, ayni PlacedAt'e sahip satirlarin sirasi providera
            // (hatta sorgu planina) gore degisir ve sayfalar arasi kayma olur.
            .OrderByDescending(o => o.PlacedAt)
            .ThenBy(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderSummary(
                o.Id,
                o.CustomerCode,
                o.Lines.Sum(l => l.Quantity * l.UnitPrice),
                o.PlacedAt))
            .ToListAsync(ct);
    }

    public Task<Order?> GetWithLinesAsync(Guid id, CancellationToken ct = default)
        => db.Orders
            .Include(o => o.Lines)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id, ct);
}
