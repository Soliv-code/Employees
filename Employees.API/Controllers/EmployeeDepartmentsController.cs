using Employees.Application;
using Employees.Application.Services;
using Employees.Domain;
using Employees.Domain.DTOs.Department;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/Employees/{employeeId}/departments")]
[ApiController]
[Tags("EmployeeDepartments")]
[Authorize(Policy = "HrOrAdmin")]
public class EmployeeDepartmentsController(
    IEmployeeRepository _repository,
    ILogger<EmployeeDepartmentsController> _logger,
    ICacheService _cacheService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(List<DepartmentEmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetDepartmentEmployees(long employeeId, CancellationToken cancellationToken)
    {
        var result = await _repository.GetDepartmentEmployeesAsync(employeeId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("current")]
    [ProducesResponseType(typeof(DepartmentEmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCurrentDepartmentEmployee(long employeeId, CancellationToken cancellationToken)
    {
        var result = await _repository.GetCurrentDepartmentEmployeeAsync(employeeId, cancellationToken);
        if (result is null)
        {
            return NotFound(new ProblemDetails { Status = 404, Title = "Current Department Assignment Not Found" });
        }
        return Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(DepartmentEmployeeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AssignDepartmentEmployee(long employeeId, [FromBody] CreateDepartmentEmployeeDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState));

        var employee = await _repository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null) return NotFound(new ProblemDetails { Status = 404, Title = "Employee Not Found" });

        var result = await _repository.AssignDepartmentEmployeeAsync(employeeId, dto, cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var resultDto = new DepartmentEmployeeDto(result.EmployeeId, result.DepartmentId, result.FromDate, result.ToDate, result.ToDate == DepartmentEmployee.ActiveToDate || result.ToDate >= today);

        _logger.LogInformation("✅ Назначен департамент: EmployeeId={EmployeeId}, DepartmentId={DepartmentId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
            employeeId, result.DepartmentId, result.FromDate, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return CreatedAtAction(nameof(GetDepartmentEmployees), new { employeeId }, resultDto);
    }

    [HttpPut]
    [ProducesResponseType(typeof(DepartmentEmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateDepartmentEmployee(long employeeId, [FromBody] UpdateDepartmentEmployeeDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return BadRequest(new ValidationProblemDetails(ModelState));

        var result = await _repository.UpdateDepartmentEmployeeAsync(employeeId, dto, cancellationToken);
        if (result is null) return NotFound(new ProblemDetails { Status = 404, Title = "Department Assignment Not Found" });

        var today = DateOnly.FromDateTime(DateTime.Now);
        var resultDto = new DepartmentEmployeeDto(result.EmployeeId, result.DepartmentId, result.FromDate, result.ToDate, result.ToDate == DepartmentEmployee.ActiveToDate || result.ToDate >= today);

        _logger.LogInformation("✏️ Департамент обновлён: EmployeeId={EmployeeId}, NewDepartmentId={DepartmentId}, RemoteIp={RemoteIp}",
            employeeId, result.DepartmentId, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return Ok(resultDto);
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CloseDepartmentEmployee(long employeeId, CancellationToken cancellationToken)
    {
        var closed = await _repository.CloseDepartmentEmployeeAsync(employeeId, cancellationToken);
        if (!closed) return NotFound(new ProblemDetails { Status = 404, Title = "Department Assignment Not Found or Already Closed" });

        _logger.LogInformation("🗑️ Департамент закрыт: EmployeeId={EmployeeId}, RemoteIp={RemoteIp}",
            employeeId, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return NoContent();
    }
}