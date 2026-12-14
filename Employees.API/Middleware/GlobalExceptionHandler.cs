using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace Employees.API.Middleware;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> _logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // 1. Логируем ошибку (сюда потом отлично встанет Serilog)
        _logger.LogError(exception, "Необработанное исключение: {Message}", exception.Message);

        // 2. Формируем Problem Details (RFC 7807)
        var problemDetails = new ProblemDetails
        {
            Status = (int)HttpStatusCode.InternalServerError,
            Title = "Внутренняя ошибка сервера",
            Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1"
        };

        // 3. В режиме разработки можно вернуть детали ошибки (стектрейс), 
        // в продакшене — никогда не светим внутреннюю кухню!
        if (httpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            problemDetails.Detail = exception.StackTrace;
        }

        httpContext.Response.StatusCode = problemDetails.Status.Value;

        // 4. Отправляем клиенту
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true; // Говорим фреймворку: "Я обработал, дальше не нужно"
    }
}