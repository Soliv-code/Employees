using Employees.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Employees.API.Extensions;

public static class InfrastructureHealthExtensions
{
    /// <summary>
    /// Проверяет доступность БД при старте приложения.
    /// Логирует результат и выбрасывает исключение при неудаче (fail-fast).
    /// </summary>
    public static async Task CheckDatabaseConnectionAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var _logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<EmployeesDbContext>();

        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync();

            if (canConnect)
            {
                _logger.LogInformation("✅ База данных доступна: {Database}", dbContext.Database.GetDbConnection().Database);
            }
            else
            {
                _logger.LogError("❌ База данных недоступна! Проверь docker compose ps");
                throw new InvalidOperationException("Не удалось подключиться к базе данных");
            }
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            _logger.LogError(ex, "❌ Ошибка при проверке подключения к БД: {Message}", ex.Message);
            throw;
        }
    }
    
    /// <summary>
    /// Проверяет доступность Seq при старте приложения.
    /// Логирует результат, но НЕ падает при ошибке (Seq не критичен).
    /// </summary>
    public static async Task CheckSeqConnectionAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var _logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        try
        {
            using var tcpClient = new System.Net.Sockets.TcpClient();

            // Пытаемся подключиться к порту Seq (5341) с таймаутом 3 секунды
            var connectTask = tcpClient.ConnectAsync("localhost", 5341);
            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(3));

            var completedTask = await Task.WhenAny(connectTask, timeoutTask);

            if (completedTask == connectTask && tcpClient.Connected)
            {
                _logger.LogInformation("✅ Seq доступен: {Url}", "http://localhost:5341");
            }
            else
            {
                _logger.LogWarning("⚠️ Seq недоступен: таймаут подключения. Логи будут писаться только в консоль.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Seq недоступен: {Message}. Логи будут писаться только в консоль.", ex.Message);
        }
    }

    /// <summary>
    /// Проверяет доступность Redis при старте приложения.
    /// Логирует результат, но НЕ падает при ошибке (кэш не критичен — API работает без него, просто медленнее).
    /// </summary>
    public static async Task CheckRedisConnectionAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var _logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var cache = scope.ServiceProvider.GetRequiredService<IDistributedCache>();

        const string testKey = "healthcheck:startup:ping";

        try
        {
            // StackExchange.Redis при недоступном сервере может зависать на переподключении,
            // поэтому оборачиваем в таймаут (как в CheckSeqConnectionAsync).
            var writeTask = cache.SetStringAsync(
                testKey,
                "pong",
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(15) });
            var timeoutTask = Task.Delay(TimeSpan.FromSeconds(5));

            var completedTask = await Task.WhenAny(writeTask, timeoutTask);

            if (completedTask == writeTask)
            {
                // Дожидаемся завершения записи (если она упала — исключения не было, но статус проверим)
                await writeTask;
                _logger.LogInformation("✅ Redis доступен: {Host}", "localhost:6379");
                await cache.RemoveAsync(testKey); // чистим тестовый ключ
            }
            else
            {
                _logger.LogWarning("⚠️ Redis недоступен: таймаут подключения. Кэш отключён, API будет работать без него.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "⚠️ Redis недоступен: {Message}. Кэш отключён, API будет работать без него.", ex.Message);
        }
    }
}
