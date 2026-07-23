using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace SatDescargaMasiva.Caching;

public class InMemorySatTokenCache : ISatTokenCache
{
    private class CacheEntry
    {
        public string Token { get; }
        public DateTime Expiration { get; }

        public CacheEntry(string token, DateTime expiration)
        {
            Token = token;
            Expiration = expiration;
        }

        public bool IsExpired => DateTime.UtcNow >= Expiration;
    }

    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();

    public Task<string?> GetAsync(string key)
    {
        if (_cache.TryGetValue(key, out var entry))
        {
            if (!entry.IsExpired)
            {
                return Task.FromResult<string?>(entry.Token);
            }
            _cache.TryRemove(key, out _);
        }
        return Task.FromResult<string?>(null);
    }

    public Task SetAsync(string key, string token, TimeSpan expiration)
    {
        var expirationTime = DateTime.UtcNow.Add(expiration);
        _cache[key] = new CacheEntry(token, expirationTime);
        return Task.CompletedTask;
    }
}
