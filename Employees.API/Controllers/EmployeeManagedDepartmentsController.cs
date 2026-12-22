using Employees.Application;
using Employees.Application.Services;
using Employees.Domain;
using Employees.Domain.DTOs.Department;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/Employees/{employeeId}/managed-departments")]
[ApiController]
[Tags("DepartmentManagers")]
[Authorize(Policy = "HrOrAdmin")]
public class EmployeeManagedDepartmentsController(
    IEmployeeRepository _repository,
    ILogger<EmployeeManagedDepartmentsController> _logger,
    ICacheService _cacheService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<DepartmentManagerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDepartmentManagers(long employeeId, CancellationToken cancellationToken)
    {
        var result = await _repository.GetDepartmentManagersAsync(employeeId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("current")]
    [ProducesResponseType(typeof(DepartmentManagerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCurrentDepartmentManager(long employeeId, CancellationToken cancellationToken)
    {
        var result = await _repository.GetCurrentDepartmentManagerAsync(employeeId, cancellationToken);
        if (result is null)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = "Current Manager Assignment Not Found" });
        }
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(DepartmentManagerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AssignDepartmentManager(long employeeId, [FromBody] CreateDepartmentManagerDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState));

        var employee = await _repository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null) return NotFound(new ProblemDetails { Status = 404, Title = "Employee Not Found" });

        var result = await _repository.AssignDepartmentManagerAsync(employeeId, dto, cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var resultDto = new DepartmentManagerDto(result.EmployeeId, result.DepartmentId, result.FromDate, result.ToDate, result.ToDate == DepartmentManager.ActiveToDate || result.ToDate >= today);

        _logger.LogInformation("✅ Назначен менеджером департамента: EmployeeId={EmployeeId}, DepartmentId={DepartmentId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
            employeeId, result.DepartmentId, result.FromDate, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return CreatedAtAction(nameof(GetDepartmentManagers), new { employeeId }, resultDto);
    }

    [HttpPut]
    [ProducesResponseType(typeof(DepartmentManagerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateDepartmentManager(long employeeId, [FromBody] UpdateDepartmentManagerDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState));

        var result = await _repository.UpdateDepartmentManagerAsync(employeeId, dto, cancellationToken);
        if (result is null) return NotFound(new ProblemDetails { Status = 404, Title = "Manager Assignment Not Found" });

        var today = DateOnly.FromDateTime(DateTime.Now);
        var resultDto = new DepartmentManagerDto(result.EmployeeId, result.DepartmentId, result.FromDate, result.ToDate, result.ToDate == DepartmentManager.ActiveToDate || result.ToDate >= today);

        _logger.LogInformation("✏️ Менеджер департамента обновлён: EmployeeId={EmployeeId}, NewDepartmentId={DepartmentId}, RemoteIp={RemoteIp}",
            employeeId, result.DepartmentId, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return Ok(resultDto);
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CloseDepartmentManager(long employeeId, CancellationToken cancellationToken)
    {
        var closed = await _repository.CloseDepartmentManagerAsync(employeeId, cancellationToken);
        if (!closed) return NotFound(new ProblemDetails { Status = 404, Title = "Manager Assignment Not Found or Already Closed" });

        _logger.LogInformation("🗑️ Менеджер департамента закрыт: EmployeeId={EmployeeId}, RemoteIp={RemoteIp}",
            employeeId, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return NoContent();
    }
}