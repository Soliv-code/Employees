using Microsoft.OpenApi;

namespace Employees.API.Extensions;

public static class SwaggerExtensions
{
    /// <summary>
    /// Регистрирует сервисы Swagger (генерация OpenAPI-документации)
    /// </summary>
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Employees API",
                Version = "v1",
                Description = "API для управления сотрудниками и подразделениями"
            });
        });

        return services;
    }

    /// <summary>
    /// Подключает Swagger UI (только для Development)
    /// </summary>
    public static WebApplication UseSwaggerDocumentation(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        return app;
    }
}
