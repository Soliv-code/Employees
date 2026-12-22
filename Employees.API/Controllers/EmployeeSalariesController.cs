using Employees.Application;
using Employees.Application.Services;
using Employees.Domain;
using Employees.Domain.DTOs.Salary;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/Employees/{employeeId}/salaries")]
[ApiController]
[Tags("Salaries")]
[Authorize(Policy = "HrOrAdmin")]
public class EmployeeSalariesController(
    IEmployeeRepository _repository,
    ILogger<EmployeeSalariesController> _logger,
    ICacheService _cacheService) : ControllerBase
{
    // 1. Получить всю историю зарплат
    [HttpGet]
    [ProducesResponseType(typeof(List<SalaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSalaries(long employeeId, CancellationToken cancellationToken)
    {
        var salaries = await _repository.GetSalariesAsync(employeeId, cancellationToken);
        return Ok(salaries);
    }

    // 2. Получить текущую активную зарплату
    [HttpGet("current")]
    [ProducesResponseType(typeof(SalaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCurrentSalary(long employeeId, CancellationToken cancellationToken)
    {
        var salary = await _repository.GetCurrentSalaryAsync(employeeId, cancellationToken);
        if (salary is null)
        {
            _logger.LogWarning("⚠️ Текущая зарплата не найдена: EmployeeId={EmployeeId}, RemoteIp={RemoteIp}",
                employeeId, HttpContext.Connection.RemoteIpAddress);
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Current Salary Not Found", Detail = $"No active salary for EmployeeId '{employeeId}'" });
        }
        return Ok(salary);
    }

    // 3. Назначить новую зарплату
    [HttpPost]
    [ProducesResponseType(typeof(SalaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AssignSalary(long employeeId, [FromBody] CreateSalaryDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("⚠️ Ошибка валидации при назначении зарплаты: EmployeeId={EmployeeId}, {Errors}, RemoteIp={RemoteIp}",
                employeeId,
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                HttpContext.Connection.RemoteIpAddress);
            return BadRequest(new ValidationProblemDetails(ModelState) { Status = StatusCodes.Status400BadRequest, Title = "Validation Error" });
        }

        var employee = await _repository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            _logger.LogWarning("⚠️ Попытка назначения зарплаты несуществующему сотруднику: EmployeeId={EmployeeId}, RemoteIp={RemoteIp}",
                employeeId, HttpContext.Connection.RemoteIpAddress);
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Employee Not Found" });
        }

        var newSalary = await _repository.AssignSalaryAsync(employeeId, dto, cancellationToken);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var resultDto = new SalaryDto(newSalary.EmployeeId, newSalary.Amount, newSalary.FromDate, newSalary.ToDate, newSalary.ToDate == Salary.ActiveToDate || newSalary.ToDate >= today);

        _logger.LogInformation("✅ Назначена зарплата: EmployeeId={EmployeeId}, Amount={Amount}, FromDate={FromDate}, RemoteIp={RemoteIp}",
            employeeId, newSalary.Amount, newSalary.FromDate, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return CreatedAtAction(nameof(GetSalaries), new { employeeId }, resultDto);
    }

    // 4. Обновить сумму текущей зарплаты
    [HttpPut("{fromDate}")]
    [ProducesResponseType(typeof(SalaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateSalary(long employeeId, DateOnly fromDate, [FromBody] UpdateSalaryDto dto, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("⚠️ Ошибка валидации при обновлении зарплаты: EmployeeId={EmployeeId}, FromDate={FromDate}, {Errors}, RemoteIp={RemoteIp}",
                employeeId, fromDate,
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                HttpContext.Connection.RemoteIpAddress);

            return BadRequest(new ValidationProblemDetails(ModelState) { Status = StatusCodes.Status400BadRequest, Title = "Validation Error" });
        }

        var updatedSalary = await _repository.UpdateSalaryAsync(employeeId, fromDate, dto, cancellationToken);
        if (updatedSalary is null)
        {
            _logger.LogWarning("⚠️ Попытка обновления несуществующей зарплаты: EmployeeId={EmployeeId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
                employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Salary Not Found" });
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        var resultDto = new SalaryDto(updatedSalary.EmployeeId, updatedSalary.Amount, updatedSalary.FromDate, updatedSalary.ToDate, updatedSalary.ToDate == Salary.ActiveToDate || updatedSalary.ToDate >= today);

        _logger.LogInformation("✏️ Зарплата обновлена: EmployeeId={EmployeeId}, FromDate={FromDate}, NewAmount={Amount}, RemoteIp={RemoteIp}",
            employeeId, fromDate, updatedSalary.Amount, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return Ok(resultDto);
    }

    // 5. Закрыть запись о зарплате
    [HttpDelete("{fromDate}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CloseSalary(long employeeId, DateOnly fromDate, CancellationToken cancellationToken)
    {
        var closed = await _repository.CloseSalaryAsync(employeeId, fromDate, cancellationToken);
        if (!closed)
        {
            _logger.LogWarning("⚠️ Не удалось закрыть зарплату: EmployeeId={EmployeeId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
                employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Salary Not Found or Already Closed" });
        }

        _logger.LogInformation("🗑️ Зарплата закрыта: EmployeeId={EmployeeId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
            employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return NoContent();
    }
}