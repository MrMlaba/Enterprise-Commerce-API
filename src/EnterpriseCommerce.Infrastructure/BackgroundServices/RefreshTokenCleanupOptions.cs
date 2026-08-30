namespace EnterpriseCommerce.Infrastructure.BackgroundServices;

public class RefreshTokenCleanupOptions
{
    public const string SectionName = "BackgroundServices:RefreshTokenCleanup";

    public bool Enabled { get; set; } = true;
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromHours(24);

    /// <summary>How long past expiry/revocation a refresh token row is kept before being purged.</summary>
    public TimeSpan RetentionPeriod { get; set; } = TimeSpan.FromDays(30);
}
