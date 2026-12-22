using Employees.API.Extensions;
using Employees.API.Filters;
using Employees.API.Middleware;
using Employees.Application;
using Employees.Application.Services;
using Employees.Infrastructure.Repositories;
using Employees.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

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
// JWT AUTHENTICATION + AUTHORIZATION (Keycloak)
// ========================================================
/*
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.Authority = "http://localhost:8080/realms/employees";
        options.RequireHttpsMetadata = false;
        options.Audience = "employees-api";

        // Критично для Keycloak: отключаем переименование claim'ов
        // (иначе realm_access может потеряться/переименоваться)
        options.MapInboundClaims = false;

        // Достаём роли из realm_access.roles и кладём как ClaimTypes.Role
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var realmAccessClaim = context.Principal?.FindFirst("realm_access");
                if (realmAccessClaim is not null)
                {
                    using var json = JsonDocument.Parse(realmAccessClaim.Value);
                    if (json.RootElement.TryGetProperty("roles", out var rolesElement)
                        && rolesElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var role in rolesElement.EnumerateArray())
                        {
                            var roleValue = role.GetString();
                            if (!string.IsNullOrEmpty(roleValue))
                            {
                                context.Principal!.AddIdentity(new ClaimsIdentity(new[]
                                {
                                    new Claim(ClaimTypes.Role, roleValue)
                                }));
                            }
                        }
                    }
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
*/
builder.Services.AddKeycloakAuthentication(builder.Configuration);


builder.Services.AddHttpClient("Keycloak", client =>
{
    var keycloakSection = builder.Configuration.GetSection("Keycloak");
    var internalUrl = keycloakSection["InternalUrl"] ?? "http://localhost:8080/realms/employees";
    client.BaseAddress = new Uri($"{internalUrl}/protocol/openid-connect/");
});
// ========================================================
// SWAGGER: добавляем схему Bearer к существующей конфигурации
// (делегаты AddSwaggerGen накапливаются, конфликта нет)
// ========================================================
builder.Services.AddSwaggerGen(c =>
{
    // 1. Определяем схему "Bearer"
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Введите 'Bearer ' [пробел] и затем ваш JWT токен."
    });

    // 2. Подключаем схему ко всем endpoints
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

// ========================================================
// HTTP-PIPELINE
// ========================================================
var app = builder.Build();

app.UseSwaggerDocumentation();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// ========================================================
// ПРОВЕРКА ИНФРАСТРУКТУРЫ
// ========================================================
await app.CheckDatabaseConnectionAsync();  // Критично — падаем при ошибке
await app.CheckSeqConnectionAsync();       // Не критично — только warning
await app.CheckRedisConnectionAsync();     // Не критично — только warning

app.Run();