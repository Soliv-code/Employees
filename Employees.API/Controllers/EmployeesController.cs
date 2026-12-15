using Employees.Application;
using Employees.Application.Common;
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

}
