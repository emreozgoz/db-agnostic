namespace DbAgnostic.Core.Domain;

/// <summary>
/// Siparis kok varligi. Bu tipte hicbir veritabani-ozel isaret yok:
/// attribute, kolon tipi, index tanimi hepsi Persistence katmaninda.
/// </summary>
public class Order
{
    private readonly List<OrderLine> _lines = [];

    private Order() { }

    public Order(string customerCode, string currency, DateTimeOffset placedAt)
    {
        Id = Guid.CreateVersion7();
        CustomerCode = customerCode;
        Currency = currency;
        PlacedAt = placedAt;
        Status = OrderStatus.Draft;
    }

    public Guid Id { get; private set; }

    public string CustomerCode { get; private set; } = null!;

    public string Currency { get; private set; } = null!;

    /// <summary>
    /// Zamani her zaman UTC-farkindalikli bir tipte tutuyoruz. DateTime kullanmak,
    /// PostgreSQL (timestamptz) ile SQL Server (datetime2) arasindaki en sik
    /// tasinabilirlik hatasinin kaynagidir.
    /// </summary>
    public DateTimeOffset PlacedAt { get; private set; }

    public OrderStatus Status { get; private set; }

    /// <summary>
    /// Optimistic concurrency token. Bilerek "rowversion" DEGIL: o tip SQL Server'a
    /// ozeldir (byte[8]), PostgreSQL karsiligi ise gizli xmin sutunudur (uint).
    /// Uygulamanin kendi urettigi bir Guid her providerda ayni sekilde calisir.
    /// Degeri AppDbContext.SaveChangesAsync icinde yenileniyor.
    /// </summary>
    public Guid ConcurrencyStamp { get; internal set; } = Guid.CreateVersion7();

    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    public decimal Total => _lines.Sum(l => l.LineTotal);

    public void AddLine(string sku, int quantity, decimal unitPrice)
    {
        if (Status != OrderStatus.Draft)
            throw new InvalidOperationException("Yalnizca taslak siparise satir eklenebilir.");

        _lines.Add(new OrderLine(Id, sku, quantity, unitPrice));
    }

    public void Submit()
    {
        if (_lines.Count == 0)
            throw new InvalidOperationException("Bos siparis gonderilemez.");

        Status = OrderStatus.Submitted;
    }
}

public class OrderLine
{
    private OrderLine() { }

    internal OrderLine(Guid orderId, string sku, int quantity, decimal unitPrice)
    {
        Id = Guid.CreateVersion7();
        OrderId = orderId;
        Sku = sku;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public string Sku { get; private set; } = null!;

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal LineTotal => Quantity * UnitPrice;
}

public enum OrderStatus
{
    Draft = 0,
    Submitted = 1,
    Shipped = 2,
    Cancelled = 3
}
