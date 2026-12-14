using Employees.Application;
using Employees.Application.Common;
using Employees.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class DepartmentsController(IDepartmentRepository _repository) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        // Намеренно вызываем невалидную операцию, чтобы поймать исключение:
        // throw new InvalidOperationException("Тестовый сбой для проверки GlobalExceptionHandler");

        var query = new PaginationQuery { Page = page, PageSize = pageSize };
        var result = await _repository.GetPagedAsync(query, cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var department = await _repository.GetByIdAsync(id, cancellationToken);

        if (department == null)
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Department Not Found",
                Detail = $"Department with id '{id}' does not exist"
            });

        // Маппим Entity в DTO
        var dto = new DepartmentDto(department.Id, department.DeptName);

        return Ok(dto);
    }


}
