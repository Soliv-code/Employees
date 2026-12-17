using Microsoft.EntityFrameworkCore;
using Employees.Infrastructure;
using Employees.Domain; // <-- Добавлено: для EmployeeGender
using Npgsql;           // <-- Добавлено: для MapEnum
using Npgsql.NameTranslation; // <-- Добавлено: для NpgsqlNullNameTranslator

namespace Employees.API.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddDbContext<EmployeesDbContext>(options =>
        {
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection"), npgsqlOptions =>
            {
                // 🔥 КРИТИЧЕСКИ ВАЖНО: Маппинг enum с указанием схемы и сохранением регистра
                npgsqlOptions.MapEnum<EmployeeGender>(
                    "employee_gender",
                    "employees",
                    new NpgsqlNullNameTranslator() // Не менять регистр (M, F)
                );

                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorCodesToAdd: null);
            });

            // Включаем показ реальных значений параметров только в Development
            if (environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
            }
        });

        return services;
    }
}