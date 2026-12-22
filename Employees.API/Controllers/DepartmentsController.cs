using Employees.API.Filters;
using Employees.Application;
using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs.Department;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Tags("Departments")]
public class DepartmentsController(
    IDepartmentRepository _repository,
    ILogger<DepartmentsController> _logger) : ControllerBase
{
    // ============================================
    // GET — доступно всем залогиненным (FallbackPolicy)
    // ============================================
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<DepartmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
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
    [ProducesResponseType(typeof(DepartmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        var department = await _repository.GetByIdAsync(id, cancellationToken);

        if (department == null)
        {
            _logger.LogWarning(
                "⚠️ Попытка получения: Департамент не найден: Id={Id}, RemoteIp={RemoteIp}",
                id,
                HttpContext.Connection.RemoteIpAddress);

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Department Not Found",
                Detail = $"Department with id '{id}' does not exist"
            });
        }

        var dto = new DepartmentDto(department.Id, department.DeptName);

        return Ok(dto);
    }

    // ============================================
    // WRITE — только HR или admin
    // ============================================
    [HttpPost]
    [Authorize(Policy = "HrOrAdmin")]
    [TypeFilter(typeof(ValidationLoggingFilter))]
    [ProducesResponseType(typeof(DepartmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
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

    [HttpPut("{id}")]
    [Authorize(Policy = "HrOrAdmin")]
    [TypeFilter(typeof(ValidationLoggingFilter))]
    [ProducesResponseType(typeof(DepartmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateDepartmentDto dto, CancellationToken cancellationToken)
    {
        // 1. Проверяем, существует ли департамент с таким ID
        var existingDepartment = await _repository.GetByIdAsync(id, cancellationToken);
        if (existingDepartment is null)
        {
            _logger.LogWarning(
                "⚠️ Попытка обновления: Департамент не найден: Id={Id}, RemoteIp={RemoteIp}",
                id,
                HttpContext.Connection.RemoteIpAddress);

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Department Not Found",
                Detail = $"Department with id '{id}' does not exist"
            });
        }

        // 2. Проверяем, не занято ли новое имя ДРУГИМ департаментом
        var existingByName = await _repository.GetByNameAsync(dto.Name, cancellationToken);
        if (existingByName is not null && existingByName.Id != id)
        {
            _logger.LogWarning(
                "⚠️ Попытка обновления: имя '{Name}' уже занято другим департаментом. Id={Id}, RemoteIp={RemoteIp}",
                dto.Name, id, HttpContext.Connection.RemoteIpAddress);

            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Department Name Already Exists",
                Detail = $"Department with name '{dto.Name}' already exists!"
            });
        }

        // 3. Обновляем данные
        existingDepartment.DeptName = dto.Name;
        var updated = await _repository.UpdateAsync(existingDepartment, cancellationToken);

        _logger.LogInformation(
            "✅ Департамент обновлён: Id={Id}, NewName={Name}",
            updated.Id, updated.DeptName);

        // 4. Возвращаем обновлённый ресурс
        var resultDto = new DepartmentDto(updated.Id, updated.DeptName);
        return Ok(resultDto);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "HrOrAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        // 1. Проверяем, существует ли департамент
        var existingDepartment = await _repository.GetByIdAsync(id, cancellationToken);
        if (existingDepartment is null)
        {
            _logger.LogWarning(
                "⚠️ Попытка удаления: Департамент не найден: Id={Id}, RemoteIp={RemoteIp}",
                id,
                HttpContext.Connection.RemoteIpAddress);

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Department Not Found",
                Detail = $"Department with id '{id}' does not exist"
            });
        }

        // 2. Удаляем
        await _repository.DeleteAsync(existingDepartment, cancellationToken);

        _logger.LogInformation(
            "✅ Департамент удалён: Id={Id}, Name={Name}",
            existingDepartment.Id,
            existingDepartment.DeptName);

        // 3. Возвращаем 204 No Content (стандарт REST)
        return NoContent();
    }

}