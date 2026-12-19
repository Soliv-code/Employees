using Employees.API.Extensions;
using Employees.API.Filters;
using Employees.API.Middleware;
using Employees.Application;
using Employees.Infrastructure.Repositories;
using Microsoft.AspNetCore.Mvc;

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

// HEALTH CHECKS
builder.Services.AddHealthChecks()
    .AddNpgSql(
        connectionString: builder.Configuration.GetConnectionString("DefaultConnection")
                          ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found."),
        name: "PostgreSQL",
        failureStatus: Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded
    );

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


// HEALTH CHECKS ENDPOINT
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = HealthCheckExtensions.WriteHealthCheckResponse
});


app.Run();