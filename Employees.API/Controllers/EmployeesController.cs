using Employees.Application;
using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs.Employee;
using Employees.Domain.DTOs.Salary;
using Employees.Domain.DTOs.Title;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class EmployeesController(
    IEmployeeRepository _repository,
    ILogger<EmployeesController> _logger) : ControllerBase
{
    // ============================================
    // EMPLOYEE (CRUD)
    // ============================================
    [HttpGet]
    [Tags("Employees")]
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
    [Tags("Employees")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        // 🔥 Теперь репозиторий возвращает сразу готовый DTO
        var dto = await _repository.GetByIdAsync(id, cancellationToken);

        if (dto is null)
        {
            _logger.LogWarning("⚠️ Попытка получения: Сотрудник не найден: Id={Id}, RemoteIp={RemoteIp}", id, HttpContext.Connection.RemoteIpAddress);
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Employee Not Found", Detail = $"Employee with id '{id}' does not exist" });
        }

        return Ok(dto);
    }

    [HttpPost]
    [Tags("Employees")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Create(
        [FromBody] CreateEmployeeDto dto,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            _logger.LogWarning(
                "⚠️ Ошибка валидации при создании сотрудника: {Errors}, RemoteIp={RemoteIp}",
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                HttpContext.Connection.RemoteIpAddress);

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

        var created = await _repository.CreateAsync(employee, cancellationToken);

        _logger.LogInformation(
            "✅ Сотрудник создан: Id={Id}, FirstName={FirstName}, LastName={LastName}, RemoteIp={RemoteIp}",
            created.Id,
            created.FirstName,
            created.LastName,
            HttpContext.Connection.RemoteIpAddress);

        // 🔥 Получаем полное представление с CurrentTitle
        var resultDto = await _repository.GetByIdAsync(created.Id, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, resultDto);
    }

    [HttpPut("{id}")]
    [Tags("Employees")]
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
                "⚠️ Ошибка валидации при обновлении сотрудника Id={Id}: {Errors}, RemoteIp={RemoteIp}",
                id,
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                HttpContext.Connection.RemoteIpAddress);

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

        // 🔥 Получаем полное представление с CurrentTitle
        var resultDto = await _repository.GetByIdAsync(id, cancellationToken);

        return Ok(resultDto);
    }

    [HttpDelete("{id}")]
    [Tags("Employees")]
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


    // ============================================
    // TITLE (CRUD)
    // ============================================

    // 1. Получить всю историю должностей
    [HttpGet("{employeeId}/titles")]
    [Tags("Titles")]
    [ProducesResponseType(typeof(List<TitleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTitles(
        long employeeId,
        CancellationToken cancellationToken)
    {
        var titles = await _repository.GetTitlesAsync(employeeId, cancellationToken);
        return Ok(titles);
    }

    // 2. Получить текущую активную должность
    // ВАЖНО: Этот маршрут должен быть ВЫШЕ маршрута с {fromDate}, чтобы "current" не воспринялся как дата
    [HttpGet("{employeeId}/titles/current")]
    [Tags("Titles")]
    [ProducesResponseType(typeof(TitleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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

    // 3. Назначить новую должность (закрывает старую, либо реактивирует архивную)
    [HttpPost("{employeeId}/titles")]
    [Tags("Titles")]
    [ProducesResponseType(typeof(TitleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignTitle(
        long employeeId,
        [FromBody] CreateTitleDto dto,
        CancellationToken cancellationToken)
    {
        // Подсунули кривую должность:
        if (!ModelState.IsValid)
        {
            _logger.LogWarning("⚠️ Ошибка валидации при назначении должности: EmployeeId={EmployeeId}, {Errors}, RemoteIp={RemoteIp}",
                employeeId,
                string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                HttpContext.Connection.RemoteIpAddress);

            return BadRequest(new
                ValidationProblemDetails(ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error"
            });
        }

        // Проверяем, существует ли сотрудник (чтобы не получить ошибку FK от БД)
        var employee = await _repository.GetByIdAsync(employeeId, cancellationToken);

        if (employee is null)
        {
            _logger.LogWarning("⚠️ Попытка назначения должности несуществующему сотруднику: EmployeeId={EmployeeId}, RemoteIp={RemoteIp}",
                employeeId, HttpContext.Connection.RemoteIpAddress);

            return NotFound(
                new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Employee Not Found",
                    Detail = $"Employee with id '{employeeId}' does not exist"
                }
            );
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

    // 4. Исправить ошибку в записи (только для активных)
    /// Метод `UpdateTitleAsync` закоментирован, т.к. тяжёлая операция которая дублирует DELETE + POST
    /// А для SoftDelete нужно переделывать схему, а мы делаем это всё на тестовых данных!
    /// Контроллер тоже будет закоментирован:
    /*
    [HttpPut("{employeeId}/titles/{fromDate}")]
    [ProducesResponseType(typeof(TitleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTitle(
        long employeeId, 
        DateOnly fromDate, 
        [FromBody] UpdateTitleDto dto, 
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(
                new ValidationProblemDetails(ModelState) 
                { 
                    Status = StatusCodes.Status400BadRequest, 
                    Title = "Validation Error" 
                }
            );

        try
        {
            var updatedTitle = await _repository.UpdateTitleAsync(employeeId, fromDate, dto, cancellationToken);

            if (updatedTitle is null)
            {
                return NotFound(
                    new ProblemDetails 
                    { 
                        Status = StatusCodes.Status404NotFound, 
                        Title = "Title Not Found", 
                        Detail = $"Title record not found for EmployeeId='{employeeId}' and FromDate='{fromDate}'" 
                    }
                );
            }

            _logger.LogInformation("✏️ Должность обновлена: EmployeeId={EmployeeId}, Title={Title}", 
                employeeId, 
                updatedTitle.TitleName);

            var today = DateOnly.FromDateTime(DateTime.Now);
            var resultDto = new TitleDto(
                updatedTitle.EmployeeId, 
                updatedTitle.TitleName, 
                updatedTitle.FromDate, 
                updatedTitle.ToDate, 
                updatedTitle.ToDate == null ||
                updatedTitle.ToDate == Title.ActiveToDate ||
                updatedTitle.ToDate >= today
            );

            return Ok(resultDto);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning("⚠️ Бизнес-правило: {Message}", ex.Message);
            return BadRequest(
                new ProblemDetails 
                { 
                    Status = StatusCodes.Status400BadRequest, 
                    Title = "Business Rule Violation", 
                    Detail = ex.Message 
                }
            );
        }
    }
    */

    // 5. Снять должность (установить to_date)
    [HttpDelete("{employeeId}/titles/{fromDate}")]
    [Tags("Titles")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CloseTitle(
        long employeeId,
        DateOnly fromDate,
        CancellationToken cancellationToken)
    {
        var closed = await _repository.CloseTitleAsync(employeeId, fromDate, cancellationToken);

        if (!closed)
        {
            _logger.LogWarning("⚠️ Не удалось снять должность: EmployeeId={EmployeeId}, FromDate={FromDate} (возможно, не найдена или уже закрыта), RemoteIp={RemoteIp}",
                employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);
            return NotFound(
                new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Title Not Found or Already Closed",
                    Detail = $"Could not close title for EmployeeId='{employeeId}' and FromDate='{fromDate}'"
                }
            );
        }

        _logger.LogInformation("🗑️ Должность снята (закрыта): EmployeeId={EmployeeId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
            employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);
        return NoContent();
    }

    // ==========================================
    // Salaries (CRUD)
    // ==========================================

    // 1. Получить всю историю зарплат сотрудника, отсортированную от новой к старой
    [HttpGet("{employeeId}/salaries")]
    [Tags("Salaries")]
    [ProducesResponseType(typeof(List<SalaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSalaries(long employeeId, CancellationToken cancellationToken)
    {
        var salaries = await _repository.GetSalariesAsync(employeeId, cancellationToken);
        return Ok(salaries);
    }

    // 2. Получить только текущую активную зарплату сотрудника (где ToDate = 9999-01-01)
    [HttpGet("{employeeId}/salaries/current")]
    [Tags("Salaries")]
    [ProducesResponseType(typeof(SalaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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

    // 3. Назначить новую зарплату сотруднику (физический INSERT, закрывает предыдущую активную)
    [HttpPost("{employeeId}/salaries")]
    [Tags("Salaries")]
    [ProducesResponseType(typeof(SalaryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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

        return CreatedAtAction(nameof(GetSalaries), new { employeeId }, resultDto);
    }

    // 4. Обновить сумму текущей зарплаты сотрудника (физический UPDATE)
    [HttpPut("{employeeId}/salaries/{fromDate}")]
    [Tags("Salaries")]
    [ProducesResponseType(typeof(SalaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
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

        return Ok(resultDto);
    }

    // 5. Закрыть запись о зарплате (установить ToDate = текущая дата)
    [HttpDelete("{employeeId}/salaries/{fromDate}")]
    [Tags("Salaries")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CloseSalary(long employeeId, DateOnly fromDate, CancellationToken cancellationToken)
    {
        var closed = await _repository.CloseSalaryAsync(employeeId, fromDate, cancellationToken);
        if (!closed)
        {
            _logger.LogWarning("⚠️ Не удалось закрыть зарплату: EmployeeId={EmployeeId}, FromDate={FromDate} (возможно, не найдена или уже закрыта), RemoteIp={RemoteIp}",
                employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Salary Not Found or Already Closed" });
        }

        _logger.LogInformation("🗑️ Зарплата закрыта: EmployeeId={EmployeeId}, FromDate={FromDate}, RemoteIp={RemoteIp}",
            employeeId, fromDate, HttpContext.Connection.RemoteIpAddress);

        return NoContent();
    }

}