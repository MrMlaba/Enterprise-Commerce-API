namespace EnterpriseCommerce.Domain.Entities;

/// <summary>
/// One cart per user. UserId references ASP.NET Core Identity's ApplicationUser (defined in the
/// Infrastructure layer) by id only — Domain never references Identity types directly.
/// </summary>
public class Cart : BaseEntity
{
    public Guid UserId { get; set; }

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}
