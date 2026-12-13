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
}
