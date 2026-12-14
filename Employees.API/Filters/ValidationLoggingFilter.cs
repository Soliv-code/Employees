using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Employees.API.Filters;

/// <summary>
/// Явный фильтр валидации. Логирует ошибки и возвращает 400 Bad Request.
/// </summary>
public class ValidationLoggingFilter : ActionFilterAttribute
{
    private readonly ILogger<ValidationLoggingFilter> _logger;

    public ValidationLoggingFilter(ILogger<ValidationLoggingFilter> logger)
    {
        _logger = logger;
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            var errors = context.ModelState
                .Where(ms => ms.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

            _logger.LogWarning(
                "⚠️ Ошибка валидации: Controller={Controller}, Action={Action}, Errors={Errors}, RemoteIp={RemoteIp}",
                context.Controller.GetType().Name,
                context.ActionDescriptor.DisplayName,
                errors,
                context.HttpContext.Connection.RemoteIpAddress);

            context.Result = new BadRequestObjectResult(new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred."
            });
        }
    }
}