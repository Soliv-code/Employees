using Microsoft.Extensions.Caching.Distributed;

namespace Employees.Application.Services;

/// <summary>
/// Абстракция над распределённым кэшем (Redis).
/// Позволяет кэшировать сложные DTO без работы с byte[] напрямую.
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Получает значение из кэша по ключу, либо создаёт через factory и сохраняет.
    /// </summary>
    /// <typeparam name="T">Тип кэшируемого значения.</typeparam>
    /// <param name="key">Ключ кэша.</param>
    /// <param name="factory">Фабрика для получения значения при cache miss.</param>
    /// <param name="options">Параметры кэширования (TTL, absolute/sliding expiration).</param>
    /// <returns>Значение из кэша или результат factory.</returns>
    Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, DistributedCacheEntryOptions options);

    /// <summary>
    /// Удаляет значение из кэша по ключу (инвалидация).
    /// </summary>
    /// <param name="key">Ключ кэша.</param>
    Task RemoveAsync(string key);

    /// <summary>
    /// Инвалидирует кэш сотрудника по ID.
    /// Вызывается после любой мутации (Update/Delete/Title/Salary/Department).
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    Task InvalidateEmployeeCacheAsync(long employeeId);

    /// <summary>
    /// Удаляет все ключи с указанным префиксом из Redis.
    /// Используется для инвалидации пагинации при Create/Delete.
    /// </summary>
    /// <param name="prefix">Префикс ключей (например, "EmployeesAPI:employees:page:").</param>
    Task RemoveByPrefixAsync(string prefix);

}