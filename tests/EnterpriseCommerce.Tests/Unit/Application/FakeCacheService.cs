using EnterpriseCommerce.Application.Interfaces;

namespace EnterpriseCommerce.Tests.Unit.Application;

/// <summary>In-memory stand-in for ICacheService so ProductService/CategoryService caching behavior is testable without a real Redis instance.</summary>
internal class FakeCacheService : ICacheService
{
    private readonly Dictionary<string, object?> _store = [];
    private readonly Dictionary<string, long> _versions = [];

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TryGetValue(key, out var value) ? (T?)value : default);

    public Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken = default)
    {
        _store[key] = value;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _store.Remove(key);
        return Task.CompletedTask;
    }

    public Task<long> GetVersionAsync(string versionKey, CancellationToken cancellationToken = default) =>
        Task.FromResult(_versions.GetValueOrDefault(versionKey, 1));

    public Task<long> BumpVersionAsync(string versionKey, CancellationToken cancellationToken = default)
    {
        var next = _versions.GetValueOrDefault(versionKey, 1) + 1;
        _versions[versionKey] = next;
        return Task.FromResult(next);
    }

    public bool Contains(string key) => _store.ContainsKey(key);
}
