using Employees.API.Extensions;
using Employees.API.Filters;
using Employees.API.Middleware;
using Employees.Application;
using Employees.Application.Services;
using Employees.Infrastructure.Repositories;
using Employees.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using StackExchange.Redis;

// Устанавливаем кодировку UTF8 для отображения emoji в консоли
Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

// ========================================================
// ЛОГИРОВАНИЕ
// ========================================================
builder.AddSerilog();

// ========================================================
// РЕГИСТРАЦИЯ ЗАВИСИМОСТЕЙ (DI)
// ========================================================
builder.Services.AddDatabase(builder.Configuration, builder.Environment);
// Подразделения:
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
// Сотрудники:
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();

// Отключаем авто-возврат 400 (штатный механизм)
builder.Services.Configure<ApiBehaviorOptions>(options =>
    options.SuppressModelStateInvalidFilter = true);

// Регистрируем глобальный фильтр валидации пагинации.
// Используем AddService (а не Add), т.к. фильтр зависит от ILogger через DI.
builder.Services.AddControllers(options =>
{
    options.Filters.AddService<PaginationValidationFilter>();
});

// Регистрируем сам фильтр в DI-контейнере (scoped = один экземпляр на запрос)
builder.Services.AddScoped<PaginationValidationFilter>();
builder.Services.AddScoped<ValidationLoggingFilter>();


builder.Services.AddSwaggerDocumentation();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// HEALTH CHECKS (по официальной документации .NET 11)
builder.Services.AddHealthChecks()
    .AddNpgSql(
        connectionString: builder.Configuration.GetConnectionString("DefaultConnection")
                          ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found."),
        name: "PostgreSQL",
        failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded
    )
    .AddRedis(
        builder.Configuration.GetConnectionString("Redis")!,
        name: "Redis",
        failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded
    );

// ========================================================
// РАСПРЕДЕЛЁННЫЙ КЭШ (Redis)
// ========================================================
var redisConnection = builder.Configuration.GetConnectionString("Redis")
    ?? throw new InvalidOperationException("Redis connection string not found.");

// Регистрируем IConnectionMultiplexer для прямого доступа к Redis (нужен для RemoveByPrefixAsync)
builder.Services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(
    StackExchange.Redis.ConnectionMultiplexer.Connect(redisConnection));

// Регистрируем IDistributedCache для стандартного кэширования
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnection;
    options.InstanceName = "EmployeesAPI:";
});

// Регистрируем наш сервис-обёртку
builder.Services.AddSingleton<ICacheService, CacheService>();


// ========================================================
// HTTP-PIPELINE
// ========================================================
var app = builder.Build();

app.UseSwaggerDocumentation();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// ========================================================
// ПРОВЕРКА ИНФРАСТРУКТУРЫ
// ========================================================
await app.CheckDatabaseConnectionAsync();  // Критично — падаем при ошибке
await app.CheckSeqConnectionAsync();       // Не критично — только warning
await app.CheckRedisConnectionAsync();     // Не критично — только warning


// ВРЕМЕННАЯ ПРОВЕРКА (потом уберём или оформим как Health Check)
/*
var cache = app.Services.GetRequiredService<Microsoft.Extensions.Caching.Distributed.IDistributedCache>();
await cache.SetStringAsync("test:ping", "pong", new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
{
    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(10)
});
Console.WriteLine("✅ Redis connection OK");
*/

// HEALTH CHECKS ENDPOINT || Раскоментируем когда будет инфраструктура!
//app.MapHealthChecks("/health");


app.Run();