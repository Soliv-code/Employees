using Employees.API.Filters;
using Employees.Application;
using Employees.Application.Common;
using Employees.Application.Exceptions;
using Employees.Domain;
using Employees.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class DepartmentsController(IDepartmentRepository _repository, ILogger<DepartmentsController> _logger) : ControllerBase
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

    [HttpPost]
    [TypeFilter(typeof(ValidationLoggingFilter))]
    public async Task<IActionResult> Create([FromBody] CreateDepartmentDto dto, CancellationToken cancellationToken)
    {
        // 1. Проверяем дубликат по ID
        var existingById = await _repository.GetByIdAsync(dto.Id, cancellationToken);
        if (existingById is not null)
        {
            _logger.LogWarning("⚠️ Попытка создания дубликата департамента: Id={Id}, Name={Name}, RemoteIp={RemoteIp}", dto.Id, dto.Name, HttpContext.Connection.RemoteIpAddress);
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Department Already Exists",
                Detail = $"Department with id '{dto.Id}' already exists!"
            });
        }

        // 2. Проверяем дубликат по Имени (используем dto.Name)
        var existingByName = await _repository.GetByNameAsync(dto.Name, cancellationToken);
        if (existingByName is not null)
        {
            _logger.LogWarning("⚠️ Попытка создания дубликата департамента: Id={Id}, Name={Name}, RemoteIp={RemoteIp}", dto.Id, dto.Name, HttpContext.Connection.RemoteIpAddress);
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Department Name Already Exists",
                Detail = $"Department with name '{dto.Name}' already exists!"
            });
        }

        // 3. Маппим DTO в Entity (обрати внимание на DeptName = dto.Name)
        var department = new Department
        {
            Id = dto.Id,
            DeptName = dto.Name
        };

        // 4. Сохраняем в БД
        var created = await _repository.CreateAsync(department, cancellationToken);

        _logger.LogInformation("✅ Департамент создан: Id={Id}, Name={Name}", created.Id, created.DeptName);

        // 5. Возвращаем 201 Created
        var resultDto = new DepartmentDto(created.Id, created.DeptName);
        return CreatedAtAction(nameof(GetById), new { id = resultDto.Id }, resultDto);
    }
}
