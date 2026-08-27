namespace EnterpriseCommerce.Application.Interfaces;

/// <summary>
/// A best-effort read-through cache abstraction. Implementations must treat the backing store as
/// unavailable-tolerant: caching is a performance optimization, never a hard dependency, so a down
/// cache should degrade to "always miss" rather than surface an error to the caller.
/// </summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default);

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Current value of a monotonically increasing version counter (defaults to 1 if never bumped).</summary>
    Task<long> GetVersionAsync(string versionKey, CancellationToken cancellationToken = default);

    /// <summary>Atomically increments a version counter and returns the new value.</summary>
    Task<long> BumpVersionAsync(string versionKey, CancellationToken cancellationToken = default);
}
