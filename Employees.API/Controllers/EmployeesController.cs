using Employees.Application;
using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs.Employee;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class EmployeesController(
    IEmployeeRepository _repository,
    ILogger<EmployeesController> _logger) : ControllerBase
{
    [HttpGet]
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
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var employee = await _repository.GetByIdAsync(id, cancellationToken);

        if (employee is null)
        {
            // 🔥 Единый шаблон лога для 404
            _logger.LogWarning(
                "⚠️ Попытка получения: Сотрудник не найден: Id={Id}, RemoteIp={RemoteIp}",
                id,
                HttpContext.Connection.RemoteIpAddress);

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Employee Not Found",
                Detail = $"Employee with id '{id}' does not exist"
            });
        }

        // Маппим Entity в DTO
        var dto = new EmployeeDto(
            employee.Id,
            employee.BirthDate,
            employee.FirstName,
            employee.LastName,
            employee.Gender.ToString(),
            employee.HireDate
        );

        return Ok(dto);
    }

    [HttpPost]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
    [FromBody] CreateEmployeeDto dto,
    CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            _logger.LogWarning(
                "⚠️ Ошибка валидации при создании сотрудника: {Errors}",
                string.Join("; ", errors));

            if (!ModelState.IsValid)
            {
                _logger.LogWarning(
                    "⚠️ Ошибка валидации при создании сотрудника: {Errors}",
                    string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

                return BadRequest(new ValidationProblemDetails(ModelState)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation Error",
                    Detail = "One or more validation errors occurred"
                });
            }
        }

        var employee = new Employee
        {
            BirthDate = dto.BirthDate,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Gender = Enum.Parse<EmployeeGender>(dto.Gender),
            HireDate = dto.HireDate
        };

        var created = await _repository.CreateAsync(employee, cancellationToken);

        _logger.LogInformation(
            "✅ Сотрудник создан: Id={Id}, FirstName={FirstName}, LastName={LastName}, RemoteIp={RemoteIp}",
            created.Id,
            created.FirstName,
            created.LastName,
            HttpContext.Connection.RemoteIpAddress);

        var resultDto = new EmployeeDto(
            created.Id,
            created.BirthDate,
            created.FirstName,
            created.LastName,
            created.Gender.ToString(),
            created.HireDate
        );

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, resultDto);
    }

    [HttpPut("{id}")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Update(
        long id,
        [FromBody] UpdateEmployeeDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning(
                "⚠️ Ошибка валидации при обновлении сотрудника Id={Id}: {Errors}",
                id,
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));

            return BadRequest(new ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Detail = "One or more validation errors occurred"
            });
        }

        var employee = new Employee
        {
            BirthDate = dto.BirthDate,
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            Gender = Enum.Parse<EmployeeGender>(dto.Gender),
            HireDate = dto.HireDate
        };

        var updated = await _repository.UpdateAsync(id, employee, cancellationToken);

        if (updated is null)
        {
            _logger.LogWarning(
                "⚠️ Попытка обновления: Сотрудник не найден: Id={Id}, RemoteIp={RemoteIp}",
                id,
                HttpContext.Connection.RemoteIpAddress);

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Employee Not Found",
                Detail = $"Employee with id '{id}' does not exist"
            });
        }

        _logger.LogInformation(
            "✏️ Сотрудник обновлён: Id={Id}, FirstName={FirstName}, LastName={LastName}, RemoteIp={RemoteIp}",
            updated.Id,
            updated.FirstName,
            updated.LastName,
            HttpContext.Connection.RemoteIpAddress);

        var resultDto = new EmployeeDto(
            updated.Id,
            updated.BirthDate,
            updated.FirstName,
            updated.LastName,
            updated.Gender.ToString(),
            updated.HireDate
        );

        return Ok(resultDto);
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var deleted = await _repository.DeleteAsync(id, cancellationToken);

        if (!deleted)
        {
            _logger.LogWarning(
                "⚠️ Попытка удаления: Сотрудник не найден: Id={Id}, RemoteIp={RemoteIp}",
                id,
                HttpContext.Connection.RemoteIpAddress);

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Employee Not Found",
                Detail = $"Employee with id '{id}' does not exist"
            });
        }

        _logger.LogInformation(
            "🗑️ Сотрудник удалён: Id={Id}, RemoteIp={RemoteIp}",
            id,
            HttpContext.Connection.RemoteIpAddress);

        return NoContent();
    }

}
