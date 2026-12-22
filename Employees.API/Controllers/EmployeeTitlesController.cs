using Employees.Application;
using Employees.Application.Services;
using Employees.Domain;
using Employees.Domain.DTOs.Title;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/Employees/{employeeId}/titles")]
[ApiController]
[Tags("Titles")]
[Authorize(Policy = "HrOrAdmin")]
public class EmployeeTitlesController(
    IEmployeeRepository _repository,
    ILogger<EmployeeTitlesController> _logger,
    ICacheService _cacheService) : ControllerBase
{
    // 1. Получить всю историю должностей
    [HttpGet]
    [ProducesResponseType(typeof(List<TitleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetTitles(
        long employeeId,
        CancellationToken cancellationToken)
    {
        var titles = await _repository.GetTitlesAsync(employeeId, cancellationToken);
        return Ok(titles);
    }

    // 2. Получить текущую активную должность
    [HttpGet("current")]
    [ProducesResponseType(typeof(TitleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCurrentTitle(
        long employeeId,
        CancellationToken cancellationToken)
    {
        var title = await _repository.GetCurrentTitleAsync(employeeId, cancellationToken);

        if (title is null)
        {
            _logger.LogWarning("⚠️ Текущая должность не найдена: EmployeeId={EmployeeId}, RemoteIp={RemoteIp}", employeeId, HttpContext.Connection.RemoteIpAddress);
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Current Title Not Found", Detail = $"Employee with id '{employeeId}' has no active title" });
        }

        return Ok(title);
    }

    // 3. Назначить новую должность
    [HttpPost]
    [ProducesResponseType(typeof(TitleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AssignTitle(
        long employeeId,
        [FromBody] CreateTitleDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("⚠️ Ошибка валидации при назначении должности: EmployeeId={EmployeeId}, {Errors}, RemoteIp={RemoteIp}",
                employeeId,
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                HttpContext.Connection.RemoteIpAddress);

            await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
            return BadRequest(new ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error"
            });
        }

        var employee = await _repository.GetByIdAsync(employeeId, cancellationToken);
        if (employee is null)
        {
            _logger.LogWarning("⚠️ Попытка назначения должности несуществующему сотруднику: EmployeeId={EmployeeId}, RemoteIp={RemoteIp}",
                employeeId, HttpContext.Connection.RemoteIpAddress);

            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Employee Not Found",
                Detail = $"Employee with id '{employeeId}' does not exist"
            });
        }

        var newTitle = await _repository.AssignTitleAsync(employeeId, dto, cancellationToken);

        _logger.LogInformation("✅ Назначена должность: EmployeeId={EmployeeId}, Title={Title}, FromDate={FromDate}, RemoteIp={RemoteIp}",
            employeeId, newTitle.TitleName, newTitle.FromDate, HttpContext.Connection.RemoteIpAddress);

        var today = DateOnly.FromDateTime(DateTime.Now);
        var resultDto = new TitleDto(
            newTitle.EmployeeId,
            newTitle.TitleName,
            newTitle.FromDate,
            newTitle.ToDate,
            newTitle.ToDate == null ||
            newTitle.ToDate == Title.ActiveToDate ||
            newTitle.ToDate >= today
        );

        return CreatedAtAction(nameof(GetTitles), new { employeeId }, resultDto);
    }

    // 5. Снять должность (установить to_date)
    [HttpDelete("{fromDate}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CloseTitle(
        long employeeId,
        DateOnly fromDate,
        CancellationToken cancellationToken)
    {
        var closed = await _repository.CloseTitleAsync(employeeId, fromDate, cancellationToken);

        if (!closed)
        {
            _logger.LogWarning("⚠️ Не удалось снять должность: EmployeeId={EmployeeId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
                employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);
            return NotFound(new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Title Not Found or Already Closed",
                Detail = $"Could not close title for EmployeeId='{employeeId}' and FromDate='{fromDate}'"
            });
        }

        _logger.LogInformation("🗑️ Должность снята (закрыта): EmployeeId={EmployeeId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
            employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);

        await _cacheService.InvalidateEmployeeTreeCacheAsync(employeeId);
        return NoContent();
    }

}