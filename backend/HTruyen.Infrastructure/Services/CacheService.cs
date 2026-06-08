using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using HTruyen.Domain.Interfaces;

namespace HTruyen.Infrastructure.Services
{
    public class CacheService : ICacheService
    {
        private readonly IDistributedCache _distributedCache;
        private readonly IMemoryCache _memoryCache;
        private readonly ILogger<CacheService> _logger;
        private static bool _redisUnavailable = false;
        private static DateTime _lastRedisAttempt = DateTime.MinValue;
        private static readonly TimeSpan RedisRetryInterval = TimeSpan.FromMinutes(2);

        public CacheService(
            IDistributedCache distributedCache,
            IMemoryCache memoryCache,
            ILogger<CacheService> logger)
        {
            _distributedCache = distributedCache;
            _memoryCache = memoryCache;
            _logger = logger;
        }

        public async Task<T?> GetAsync<T>(string key)
        {
            if (IsRedisAvailable())
            {
                try
                {
                    var cachedData = await _distributedCache.GetStringAsync(key);
                    if (!string.IsNullOrEmpty(cachedData))
                    {
                        return JsonSerializer.Deserialize<T>(cachedData);
                    }
                    return default;
                }
                catch (Exception ex)
                {
                    MarkRedisUnavailable(ex);
                }
            }

            // Fallback to IMemoryCache
            _logger.LogDebug($"Redis fallback: Reading key '{key}' from MemoryCache");
            return _memoryCache.Get<T>(key);
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
        {
            var serialized = JsonSerializer.Serialize(value);

            if (IsRedisAvailable())
            {
                try
                {
                    var options = new DistributedCacheEntryOptions();
                    if (expiry.HasValue)
                    {
                        options.AbsoluteExpirationRelativeToNow = expiry;
                    }
                    else
                    {
                        options.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(2); // Default 2 hours
                    }

                    await _distributedCache.SetStringAsync(key, serialized, options);
                    return;
                }
                catch (Exception ex)
                {
                    MarkRedisUnavailable(ex);
                }
            }

            // Fallback to IMemoryCache
            _logger.LogDebug($"Redis fallback: Writing key '{key}' to MemoryCache");
            var memoryOptions = new MemoryCacheEntryOptions();
            if (expiry.HasValue)
            {
                memoryOptions.AbsoluteExpirationRelativeToNow = expiry;
            }
            else
            {
                memoryOptions.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(2);
            }

            _memoryCache.Set(key, value, memoryOptions);
        }

        public async Task RemoveAsync(string key)
        {
            if (IsRedisAvailable())
            {
                try
                {
                    await _distributedCache.RemoveAsync(key);
                    return;
                }
                catch (Exception ex)
                {
                    MarkRedisUnavailable(ex);
                }
            }

            // Fallback to IMemoryCache
            _logger.LogDebug($"Redis fallback: Removing key '{key}' from MemoryCache");
            _memoryCache.Remove(key);
        }

        private bool IsRedisAvailable()
        {
            if (_redisUnavailable)
            {
                // Check if we should retry Redis
                if (DateTime.UtcNow - _lastRedisAttempt > RedisRetryInterval)
                {
                    _logger.LogInformation("Attempting to reconnect to Redis...");
                    _redisUnavailable = false; // Give it another try
                }
                else
                {
                    return false;
                }
            }
            return true;
        }

        private void MarkRedisUnavailable(Exception ex)
        {
            _redisUnavailable = true;
            _lastRedisAttempt = DateTime.UtcNow;
            _logger.LogWarning($"Redis server is offline or unreachable. Falling back to In-Memory cache. Error: {ex.Message}");
        }
    }
}
