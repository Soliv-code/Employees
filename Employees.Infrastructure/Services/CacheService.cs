using System.Text.Json;
using Employees.Application.Services;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Employees.Infrastructure.Services;

/// <summary>
/// Реализация <see cref="ICacheService"/> на базе <see cref="IDistributedCache"/> (Redis).
/// </summary>
public class CacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    private readonly ILogger<CacheService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly string _instanceName;

    public CacheService(
        IDistributedCache cache,
        IConnectionMultiplexer connectionMultiplexer,
        ILogger<CacheService> logger)
    {
        _cache = cache;
        _connectionMultiplexer = connectionMultiplexer;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
        // Получаем InstanceName из конфигурации (хардкодим, т.к. он же в Program.cs)
        _instanceName = "EmployeesAPI:";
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

    public async Task InvalidateEmployeeTreeCacheAsync(long employeeId)
    {
        // Удаляем всё дерево кэша: employee:{id}, employee:{id}:titles, employee:{id}:salaries и т.д.
        await RemoveByPrefixAsync($"employee:{employeeId}");
        _logger.LogInformation("🗑️ Инвалидировано дерево кэша сотрудника: employee:{Id}*", employeeId);
    }

    public async Task RemoveByPrefixAsync(string prefix)
    {
        try
        {
            var database = _connectionMultiplexer.GetDatabase();
            var endpoints = _connectionMultiplexer.GetEndPoints();
            var server = _connectionMultiplexer.GetServer(endpoints.First());

            // Ищем ключи с префиксом (учитываем InstanceName)
            var fullPrefix = $"{_instanceName}{prefix}";
            var keys = server.Keys(pattern: $"{fullPrefix}*").ToArray();

            if (keys.Length > 0)
            {
                await database.KeyDeleteAsync(keys);
                _logger.LogInformation("🗑️ Удалено из кэша по префиксу: {Prefix} ({Count} ключей)", prefix, keys.Length);
            }
            else
            {
                _logger.LogInformation("ℹ️ Ключей с префиксом {Prefix} не найдено, удаление пропущено", prefix);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Ошибка при удалении ключей по префиксу {Prefix}", prefix);
        }
    }
}