using Employees.Application;
using Employees.Application.Common;
using Employees.Application.Services;
using Employees.Domain;
using Employees.Domain.Common;
using Employees.Domain.DTOs.Employee;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Tags("Employees")]
[Authorize(Policy = "HrOrAdmin")]
public class EmployeesController(
    IEmployeeRepository _repository,
    ILogger<EmployeesController> _logger,
    ICacheService _cacheService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(PagedResult<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new PaginationQuery { Page = page, PageSize = pageSize };
        var result = await _repository.GetPagedAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var result = await _repository.GetByIdAsync(id, cancellationToken);

        // Единая точка маппинга Result -> IActionResult
        if (result.IsFailure)
        {
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Employee Not Found",
                Detail = result.Error?.Message
            });
        }

        // Value уже является готовым DTO! Никаких лишних мапперов.
        return Ok(result.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeDto dto,
        CancellationToken cancellationToken)
    {
        // 1. Проверяем ModelState и конвертируем в Error.Validation
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            _logger.LogWarning(
                "⚠️ Ошибка валидации при создании сотрудника: {Errors}, RemoteIp={RemoteIp}",
                string.Join("; ", errors),
                HttpContext.Connection.RemoteIpAddress);

            return BadRequest(new ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Detail = "One or more validation errors occurred"
            });
        }

        // 2. Маппим DTO в Entity
        var employee = new Employee
        {
            BirthDate = dto.BirthDate,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Gender = Enum.Parse<EmployeeGender>(dto.Gender),
            HireDate = dto.HireDate
        };

        // 3. Вызываем репозиторий
        var result = await _repository.CreateAsync(employee, cancellationToken);

        // 4. Обрабатываем результат
        if (result.IsFailure)
        {
            _logger.LogError(
                "❌ Ошибка создания сотрудника: {Error}, RemoteIp={RemoteIp}",
                result.Error!.Message,
                HttpContext.Connection.RemoteIpAddress);

            return result.Error.Type switch
            {
                Error.ErrorType.Conflict => Conflict(new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Employee Already Exists",
                    Detail = result.Error.Message
                }),

                // Все остальные ошибки (включая Internal) маппим на 500
                _ => StatusCode(500, new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Internal Server Error",
                    Detail = result.Error.Message
                })
            };
        }

        // 5. Успех — инвалидируем кэш и возвращаем 201 Created
        const int pageSize = 10;
        var totalCount = await _repository.GetTotalCountAsync(cancellationToken);
        var lastPage = (int)Math.Ceiling((double)totalCount / pageSize);
        await _cacheService.RemoveAsync($"employees:page:{lastPage}:size:{pageSize}");

        _logger.LogInformation(
            "✅ Сотрудник создан: Id={Id}, FirstName={FirstName}, LastName={LastName}, RemoteIp={RemoteIp}",
            result.Value!.Id,
            result.Value.FirstName,
            result.Value.LastName,
            HttpContext.Connection.RemoteIpAddress);

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }
    
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateEmployeeDto dto,
        CancellationToken cancellationToken)
    {
        // 1. Проверяем ModelState
        if (!ModelState.IsValid)
        {
            _logger.LogWarning(
                "⚠️ Ошибка валидации при обновлении сотрудника Id={Id}: {Errors}, RemoteIp={RemoteIp}",
                id,
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                HttpContext.Connection.RemoteIpAddress);

            return BadRequest(new ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Detail = "One or more validation errors occurred"
            });
        }

        // 2. Маппим DTO в Entity
        var employee = new Employee
        {
            BirthDate = dto.BirthDate,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Gender = Enum.Parse<EmployeeGender>(dto.Gender),
            HireDate = dto.HireDate
        };

        // 3. Вызываем репозиторий
        var result = await _repository.UpdateAsync(id, employee, cancellationToken);

        // 4. Обрабатываем результат
        if (result.IsFailure)
        {
            if (result.Error!.Type == Error.ErrorType.NotFound)
            {
                _logger.LogWarning(
                    "⚠️ Попытка обновления: Сотрудник не найден: Id={Id}, RemoteIp={RemoteIp}",
                    id,
                    HttpContext.Connection.RemoteIpAddress);

                return NotFound(new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Employee Not Found",
                    Detail = result.Error.Message
                });
            }

            // Все остальные ошибки (Internal и т.д.) → 500
            _logger.LogError(
                "❌ Ошибка обновления сотрудника Id={Id}: {Error}, RemoteIp={RemoteIp}",
                id,
                result.Error.Message,
                HttpContext.Connection.RemoteIpAddress);

            return StatusCode(500, new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Internal Server Error",
                Detail = result.Error.Message
            });
        }

        // 5. Успех — инвалидируем кэш и возвращаем 200 OK
        await _cacheService.InvalidateEmployeeTreeCacheAsync(id);

        _logger.LogInformation(
            "✏️ Сотрудник обновлён: Id={Id}, FirstName={FirstName}, LastName={LastName}, RemoteIp={RemoteIp}",
            id,
            result.Value!.FirstName,
            result.Value.LastName,
            HttpContext.Connection.RemoteIpAddress);

        return Ok(result.Value);
    }
    
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var result = await _repository.DeleteAsync(id, cancellationToken);

        if (result.IsFailure)
        {
            _logger.LogWarning(
                "⚠️ Попытка удаления: Сотрудник не найден: Id={Id}, RemoteIp={RemoteIp}",
                id,
                HttpContext.Connection.RemoteIpAddress);

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Employee Not Found",
                Detail = result.Error!.Message // Выше уже убедились что он не null 100%,
                                               // По этому сделаем (Null-forgiving operator)
                                               // чтобы лишний раз не триггериь Intellisense
            });
        }

        await _cacheService.InvalidateEmployeeTreeCacheAsync(id);
        await _cacheService.RemoveByPrefixAsync("employees:page:");

        _logger.LogInformation(
            "🗑️ Сотрудник удалён: Id={Id}, RemoteIp={RemoteIp}",
            id,
            HttpContext.Connection.RemoteIpAddress);

        return NoContent();
    }
}