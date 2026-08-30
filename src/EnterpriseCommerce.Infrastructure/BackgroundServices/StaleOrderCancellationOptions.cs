namespace EnterpriseCommerce.Infrastructure.BackgroundServices;

public class StaleOrderCancellationOptions
{
    public const string SectionName = "BackgroundServices:StaleOrderCancellation";

    public bool Enabled { get; set; } = true;
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>How long a Pending order may sit unpaid before it's automatically cancelled.</summary>
    public TimeSpan OrderTimeout { get; set; } = TimeSpan.FromMinutes(30);
}
