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

    // Просто достала эта ошибка, не хочу я её обрабатывать, всё равно  graceful degradation остаётся чистым.
#pragma warning disable CS8614 // Nullability of reference types in type of parameter doesn't match implicitly implemented member.
    public async Task<T?> GetOrSetAsync<T>(
#pragma warning restore CS8614 // Nullability of reference types in type of parameter doesn't match implicitly implemented member.
        string key,
        Func<Task<T?>> factory,
        DistributedCacheEntryOptions? options = null)
    {
        // 1. Попытка чтения из кэша
        try
        {
            var cached = await _cache.GetStringAsync(key);
            if (!string.IsNullOrEmpty(cached))
            {
                _logger.LogInformation("🟢 Кэш HIT: {Key}", key);
                return JsonSerializer.Deserialize<T>(cached);
            }
            _logger.LogInformation("🔴 Кэш MISS: {Key}", key);
        }
        catch (Exception ex) when (ex is RedisConnectionException or TimeoutException)
        {
            _logger.LogWarning(ex, "⚠️ Ошибка чтения Redis для ключа: {Key}, переходим к БД", key);

            // Продолжаем выполнение — идём в БД
        }

        // 2. ВЫЗЫВАЕМ FACTORY ЯВНО (это и есть обращение к БД)
        // Если мы сюда дошли, значит либо кэш miss, либо Redis недоступен
        T? value;
        try
        {
            value = await factory(); // Запрос к БД!
        }
        catch (Exception ex)
        {
            // Если сама БД упала — это уже критическая ошибка, пробрасываем дальше
            _logger.LogError(ex, "❌ Ошибка запроса к БД для ключа: {Key}", key);
            throw;
        }

        // 3. Попытка записи в кэш (тоже с защитой)
        if (value is not null)
        {
            try
            {
                var serialized = JsonSerializer.Serialize(value);
                await _cache.SetStringAsync(key, serialized, options ?? new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                });
                _logger.LogInformation("💾 Кэш SET: {Key}", key);
            }
            catch (Exception ex) when (ex is RedisConnectionException or TimeoutException)
            {
                _logger.LogWarning(ex, "⚠️ Не удалось закешировать результат для ключа: {Key}", key);
                // Не прерываем выполнение — данные уже получены из БД
            }
        }

        return value;
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            await _cache.RemoveAsync(key);
            _logger.LogInformation("🗑️ Удалено из кэша: {Key}", key);
        }
        catch (Exception ex) when (ex is RedisConnectionException or TimeoutException)
        {
            // ⚠️ Graceful degradation: логируем, но НЕ прерываем выполнение
            _logger.LogWarning(ex, "⚠️ Ошибка удаления ключа кэша: {Key}. Изменение данных в БД прошло успешно, но инвалидация кэша была пропущена.", key);
        }
    }

    public async Task InvalidateEmployeeTreeCacheAsync(long employeeId)
    {
        try
        {
            await RemoveByPrefixAsync($"employee:{employeeId}");
            _logger.LogInformation("🗑️ Инвалидировано дерево кэша сотрудника: employee:{Id}*", employeeId);
        }
        catch (Exception ex)
        {
            // На случай если RemoveByPrefixAsync выбросит что-то непредвиденное
            _logger.LogError(ex, "❌ Критическая ошибка при инвалидации дерева кэша сотруника: employee:{Id}", employeeId);
            // Не пробрасываем — мутация в БД уже прошла
        }
    }

    public async Task RemoveByPrefixAsync(string prefix)
    {
        try
        {
            var database = _connectionMultiplexer.GetDatabase();
            var endpoints = _connectionMultiplexer.GetEndPoints();

            if (endpoints.Length == 0)
            {
                _logger.LogWarning("⚠️ Нет доступных endpoints Redis. Пропуск удаления префикса: {Prefix}", prefix);
                return;
            }

            var server = _connectionMultiplexer.GetServer(endpoints.First());
            var fullPrefix = $"{_instanceName}{prefix}";

            // Keys() может выбросить исключение при отсутствии соединения
            var keys = server.Keys(pattern: $"{fullPrefix}*").ToArray();

            if (keys.Length > 0)
            {
                await database.KeyDeleteAsync(keys);
                _logger.LogInformation("🗑️ Удалено из кэша по префиксу: {Prefix} ({Count} ключей)", prefix, keys.Length);
            }
            else
            {
                _logger.LogInformation("ℹ️ Ключей с префиксом {Prefix} не найдено", prefix);
            }
        }
        catch (Exception ex) when (ex is RedisConnectionException or TimeoutException or RedisServerException)
        {
            // ⚠️ Явная graceful degradation для операций удаления
            _logger.LogWarning(ex, "⚠️ Redis недоступен при удалении по префиксу: {Prefix}. Кэш может быть устаревшим, но мутация данных прошла успешно.", prefix);
        }
    }
}