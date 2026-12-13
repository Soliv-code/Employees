using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;

namespace Employees.API.Filters;

/// <summary>
/// Глобальный фильтр валидации параметров пагинации.
/// Проверяет, что page >= 1 и 1 <= pageSize <= 100.
/// Логирует все попытки невалидных запросов.
/// </summary>
public class PaginationValidationFilter(ILogger<PaginationValidationFilter> logger) : IActionFilter
{
    private const int MinPage = 1;
    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;

    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ActionArguments.TryGetValue("page", out var pageObj) &&
            context.ActionArguments.TryGetValue("pageSize", out var pageSizeObj))
        {
            var page = Convert.ToInt32(pageObj);
            var pageSize = Convert.ToInt32(pageSizeObj);

            if (page < MinPage || pageSize < MinPageSize || pageSize > MaxPageSize)
            {
                // 🔴 Логируем попытку невалидного запроса
                logger.LogWarning(
                    "⚠️ Попытка невалидной пагинации: Controller={Controller}, Action={Action}, Page={Page}, PageSize={PageSize}, RemoteIp={RemoteIp}",
                    context.Controller.GetType().Name,
                    context.ActionDescriptor.DisplayName,
                    page,
                    pageSize,
                    context.HttpContext.Connection.RemoteIpAddress);

                context.Result = new BadRequestObjectResult(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Некорректные параметры пагинации",
                    Detail = $"page должен быть >= {MinPage}, pageSize должен быть от {MinPageSize} до {MaxPageSize}"
                });
            }
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}