using System.Text.Json;
using EnterpriseCommerce.Application.Interfaces;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace EnterpriseCommerce.Infrastructure.Caching;

/// <summary>
/// Every operation swallows RedisException/RedisTimeoutException and logs a warning instead of
/// throwing — a cache outage should degrade the API to "slower" (hitting Postgres directly), not
/// "down". See IConnectionMultiplexer's registration (AbortOnConnectFail = false) for the other half
/// of this: the API must also start successfully even if Redis isn't reachable yet.
/// </summary>
public class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(IConnectionMultiplexer redis, ILogger<RedisCacheService> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    private IDatabase Db => _redis.GetDatabase();

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var value = await Db.StringGetAsync(key);
            return value.HasValue ? JsonSerializer.Deserialize<T>((string)value!) : default;
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis unavailable; treating cache miss for key {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        try
        {
            await Db.StringSetAsync(key, JsonSerializer.Serialize(value), expiration);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis unavailable; skipping cache write for key {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await Db.KeyDeleteAsync(key);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis unavailable; skipping cache invalidation for key {Key}", key);
        }
    }

    public async Task<long> GetVersionAsync(string versionKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var value = await Db.StringGetAsync(versionKey);
            return value.HasValue ? (long)value : 1;
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis unavailable; defaulting version for key {Key}", versionKey);
            return 1;
        }
    }

    public async Task<long> BumpVersionAsync(string versionKey, CancellationToken cancellationToken = default)
    {
        try
        {
            return await Db.StringIncrementAsync(versionKey);
        }
        catch (RedisException ex)
        {
            _logger.LogWarning(ex, "Redis unavailable; cannot bump version for key {Key} — stale list cache entries may linger until their TTL expires", versionKey);
            return 1;
        }
    }
}
