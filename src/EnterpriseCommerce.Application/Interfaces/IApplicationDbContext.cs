using EnterpriseCommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseCommerce.Application.Interfaces;

/// <summary>
/// The subset of AppDbContext that Application-layer services query against. Lets services that
/// orchestrate pure domain/business logic (Products, Categories, and later Cart/Orders/Inventory)
/// live in Application and stay testable — via EF Core's InMemory provider — without referencing
/// Infrastructure or any provider-specific package (Npgsql, Identity). Services that inherently wrap
/// a specific framework (Identity for Auth, JWT libraries) still live in Infrastructure instead,
/// since there's no meaningful abstraction to put in front of those without adding pure ceremony.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductImage> ProductImages { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<InventoryItem> InventoryItems { get; }
    DbSet<InventoryMovement> InventoryMovements { get; }
    DbSet<Cart> Carts { get; }
    DbSet<CartItem> CartItems { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<Payment> Payments { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AuditLog> AuditLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
