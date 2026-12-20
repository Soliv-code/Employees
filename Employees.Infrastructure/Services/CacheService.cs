using Employees.Application.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace Employees.Infrastructure.Services;

/// <summary>
/// Реализация <see cref="ICacheService"/> на базе <see cref="IDistributedCache"/> (Redis).
/// </summary>
public class CacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public CacheService(IDistributedCache cache, ILogger<CacheService> logger)
    {
        _cache = cache;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public async Task<T?> GetOrSetAsync<T>(
        string key,
        Func<Task<T>> factory,
        DistributedCacheEntryOptions options)
    {
        // 1. Пытаемся получить из кэша
        var cached = await _cache.GetStringAsync(key);
        if (cached != null)
        {
            _logger.LogInformation("🟢 Cache HIT: {Key}", key);
            return JsonSerializer.Deserialize<T>(cached, _jsonOptions);
        }

        // 2. Cache miss — получаем из БД
        _logger.LogInformation("🔴 Cache MISS: {Key} — запрос к БД", key);
        var value = await factory();

        if (value != null)
        {
            var json = JsonSerializer.Serialize(value, _jsonOptions);
            await _cache.SetStringAsync(key, json, options);
            _logger.LogInformation("💾 Записано в кэш: {Key} (TTL: {TTL} мин)", key, options.AbsoluteExpirationRelativeToNow?.TotalMinutes ?? 0);
        }

        return value;
    }
    
    public async Task RemoveAsync(string key)
    {
        await _cache.RemoveAsync(key);
        _logger.LogInformation("🗑️ Удалено из кэша: {Key}", key);
    }

    public async Task InvalidateEmployeeCacheAsync(long employeeId)
    {
        var key = $"employee:{employeeId}";
        await _cache.RemoveAsync(key);
        _logger.LogInformation("🗑️ Инвалидирован кэш сотрудника: {Key}", key);
    }

}