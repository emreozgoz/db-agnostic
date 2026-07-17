using DbAgnostic.Core.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DbAgnostic.Core.Persistence.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");

        builder.HasKey(o => o.Id);

        // Guid v7 uygulama tarafinda uretiliyor. Veritabanina ID urettirmek
        // (IDENTITY / SERIAL / SEQUENCE) her providerda farkli calisir ve
        // toplu insert'i zorlastirir.
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.CustomerCode)
            .HasMaxLength(32)
            .IsRequired();

        // ISO 4217: sabit uzunluk. IsFixedLength() -> char(3) her providerda ayni.
        builder.Property(o => o.Currency)
            .HasMaxLength(3)
            .IsFixedLength()
            .IsRequired();

        // Enum'u int olarak saklamak en tasinabilir secim: PostgreSQL'in native
        // enum tipinin SQL Server'da karsiligi yok. String de olur, int daha ucuz.
        builder.Property(o => o.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(o => o.PlacedAt).IsRequired();

        builder.Property(o => o.ConcurrencyStamp)
            .IsConcurrencyToken()
            .IsRequired();

        // Hesaplanan alan; kolona yazilmiyor.
        builder.Ignore(o => o.Total);

        builder.HasMany(o => o.Lines)
            .WithOne()
            .HasForeignKey(l => l.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Metadata
            .FindNavigation(nameof(Order.Lines))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(o => o.CustomerCode).HasDatabaseName("ix_orders_customer_code");
        builder.HasIndex(o => new { o.Status, o.PlacedAt }).HasDatabaseName("ix_orders_status_placed_at");
    }
}

public class OrderLineConfiguration : IEntityTypeConfiguration<OrderLine>
{
    public void Configure(EntityTypeBuilder<OrderLine> builder)
    {
        builder.ToTable("order_lines");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.Sku).HasMaxLength(64).IsRequired();
        builder.Property(l => l.Quantity).IsRequired();
        builder.Property(l => l.UnitPrice).IsRequired();
        builder.Ignore(l => l.LineTotal);
    }
}
