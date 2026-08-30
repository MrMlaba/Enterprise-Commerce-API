using EnterpriseCommerce.Domain.Enums;

namespace EnterpriseCommerce.Domain.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }

    /// <summary>ISO 4217 code (see Domain.Constants.Currencies) — the currency Price is denominated in. No conversion happens anywhere in this app; a cart may only ever hold items in one currency (see CartService.AddItemAsync).</summary>
    public string Currency { get; set; } = Constants.Currencies.Usd;

    public ProductStatus Status { get; set; } = ProductStatus.Draft;

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    /// <summary>
    /// Concurrency token mapped to PostgreSQL's xmin system column (configured in the EF Core layer).
    /// Guards against lost updates when price/status are edited concurrently.
    /// </summary>
    public uint RowVersion { get; set; }

    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
    public ICollection<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
