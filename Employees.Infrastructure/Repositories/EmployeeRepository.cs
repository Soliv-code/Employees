using Employees.Application;
using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs.Employee;
using Employees.Domain.DTOs.Salary;
using Employees.Domain.DTOs.Title;
using Microsoft.EntityFrameworkCore;

namespace Employees.Infrastructure.Repositories;

public class EmployeeRepository(EmployeesDbContext _context) : IEmployeeRepository
{
    // ============================================
    // Методы для управления сотруднками (Employee)
    // ============================================

    /// <inheritdoc />
    public async Task<PagedResult<EmployeeDto>> GetPagedAsync(
        PaginationQuery query, 
        CancellationToken cancellationToken = default)
    {
        // 1. Считаем общее количество записей (аналог SELECT COUNT(*) FROM employees)
        var totalCount = await _context.Employees.CountAsync(cancellationToken);

        // 2. Вычисляем, сколько записей нужно пропустить (OFFSET)
        // Если Page = 1, то offset = 0. Если Page = 2 и PageSize = 5, то offset = 5.
        var offset = (query.Page - 1) * query.PageSize;

        // 3. Получаем срез данных (аналог ORDER BY ... OFFSET @offset FETCH NEXT @pageSize ROWS ONLY)
        var items = await _context.Employees
            .AsNoTracking()
            .OrderBy(e =>  e.Id)
            .Skip(offset)
            .Take(query.PageSize)
            .Select(e => new EmployeeDto(
                e.Id, 
                e.BirthDate,
                e.FirstName,
                e.LastName,
                e.Gender.ToString(),
                e.HireDate,
                e.Titles.Where(t => t.ToDate == Title.ActiveToDate)
                    .Select(t => t.TitleName)
                    .FirstOrDefault()
                )).ToListAsync(cancellationToken);

        // 4. Собираем объект результата
        return new PagedResult<EmployeeDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    /// <inheritdoc />
    public async Task<EmployeeDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _context.Employees
            .AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EmployeeDto(
                e.Id,
                e.BirthDate,
                e.FirstName,
                e.LastName,
                e.Gender.ToString(),
                e.HireDate,
                e.Titles.Where(t => t.ToDate == Title.ActiveToDate)
                        .Select(t => t.TitleName)
                        .FirstOrDefault()
            ))
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Employee> CreateAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(cancellationToken);

        return employee;
    }

    /// <inheritdoc />
    public async Task<Employee?> UpdateAsync(long id, Employee employee, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Employees.FindAsync([id], cancellationToken);

        if (existing is null)
            return null;

        // Обновляем поля
        existing.BirthDate = employee.BirthDate;
        existing.FirstName = employee.FirstName;
        existing.LastName = employee.LastName;
        existing.Gender = employee.Gender;
        existing.HireDate = employee.HireDate;

        await _context.SaveChangesAsync(cancellationToken);

        return existing;
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var employee = await _context.Employees.FindAsync([id], cancellationToken);

        if (employee is null)
            return false;

        _context.Employees.Remove(employee);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }

    // ============================================
    // Методы для управления должностями (Title)
    // ============================================

    /// <inheritdoc />
    public async Task<List<TitleDto>> GetTitlesAsync(long employeeId, CancellationToken cancellationToken = default)
    {
        // Дата нужна чтобы определить вакансия активна или нет
        var today = DateOnly.FromDateTime(DateTime.Now);
        
        return await _context.Titles
            .AsNoTracking()
            .Where(t => t.EmployeeId == employeeId)
            .OrderByDescending(t => t.FromDate)
            .Select(t => new TitleDto(
                t.EmployeeId,
                t.TitleName,
                t.FromDate,
                t.ToDate,
                t.ToDate == null ||
                t.ToDate == Title.ActiveToDate ||
                t.ToDate >= today  // IsActive
            ))

            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TitleDto?> GetCurrentTitleAsync(long employeeId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        var title = await _context.Titles
            .AsNoTracking()
            .FirstOrDefaultAsync(t => 
            t.EmployeeId == employeeId && 
            (
                t.ToDate == null || 
                t.ToDate == Title.ActiveToDate || 
                t.ToDate >= today), cancellationToken);

        if (title == null) return null;

        return new TitleDto(title.EmployeeId, title.TitleName, title.FromDate, title.ToDate, true);
    }

    /// <inheritdoc />
    public async Task<Title> AssignTitleAsync(long employeeId, CreateTitleDto dto, CancellationToken cancellationToken = default)
    {
        // Из-за уёбищной проектировки индекса в БД: 
        // CREATE UNIQUE INDEX idx_16994_primary ON employees.title USING btree (employee_id, title, from_date);
        // Будем реанимировать трупов:

        // 1. Проверяем, есть ли уже запись с таким же EmployeeId, TitleName и FromDate
        var existingTitle = await _context.Titles
            .FirstOrDefaultAsync(t => t.EmployeeId == employeeId
                                   && t.TitleName == dto.TitleName
                                   && t.FromDate == dto.FromDate, cancellationToken);

        // 2. Если нашли — реактивируем её (просто обновляем ToDate)
        if (existingTitle != null)
        {
            existingTitle.ToDate = Title.ActiveToDate;
            await _context.SaveChangesAsync(cancellationToken);

            return existingTitle;
        }

        // 3. Если не нашли — работаем по старой схеме
        var today = DateOnly.FromDateTime(DateTime.Now);

        // 3.1. Находим текущую активную должность
        var currentTitle = await _context.Titles
            .FirstOrDefaultAsync(t => t.EmployeeId == employeeId
                                   && (t.ToDate == Title.ActiveToDate || t.ToDate >= today), cancellationToken);

        // 3.2. Если есть — закрываем её (ставим to_date = день до начала новой)
        if (currentTitle != null)
        {
            currentTitle.ToDate = dto.FromDate.AddDays(-1);
        }

        // 3.3. Создаём новую активную должность
        var newTitle = new Title
        {
            EmployeeId = employeeId,
            TitleName = dto.TitleName,
            FromDate = dto.FromDate,
            ToDate = Title.ActiveToDate
        };

        _context.Titles.Add(newTitle);
        await _context.SaveChangesAsync(cancellationToken);

        return newTitle;
    }
    
    /// <inheritdoc />
    public async Task<bool> CloseTitleAsync(long employeeId, DateOnly fromDate, CancellationToken cancellationToken = default)
    {
        var title = await _context.Titles
            .FirstOrDefaultAsync(t =>
                t.EmployeeId == employeeId &&
                t.FromDate == fromDate,
                cancellationToken
            );

        if (title is null)
            return false;

        // Закрываем только если она ещё активна
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (title.ToDate.HasValue && title.ToDate.Value < today)
        {
            return false; // Уже закрыта
        }

        title.ToDate = today;
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// Метод `UpdateTitleAsync` закоментирован, т.к. тяжёлая операция которая дублирует DELETE + POST
    /// А для SolftDelete нужно переделывать схему, а мы делаем это всё на тестовых данных!
    /// 
    /*
    /// <inheritdoc />
    public async Task<Title?> UpdateTitleAsync(long employeeId, DateOnly fromDate, UpdateTitleDto dto, CancellationToken cancellationToken = default)
    {
        var title = await _context.Titles
            .FirstOrDefaultAsync(t => t.EmployeeId == employeeId && t.FromDate == fromDate, cancellationToken);

        if (title == null) return null;

        // БИЗНЕС-ПРАВИЛО: Запрещаем редактировать закрытые (исторические) должности
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (title.ToDate.HasValue && title.ToDate.Value < today)
        {
            throw new InvalidOperationException("Нельзя редактировать исторические (закрытые) должности. Создайте корректировку.");
        }

        // Обновляем данные (FromDate не трогаем, т.к. это часть PK)
        title.TitleName = dto.TitleName;
        title.ToDate = dto.ToDate;

        await _context.SaveChangesAsync(cancellationToken);
        return title;
    }
    */

    // ==========================================
    // Методы для управления зарплатой (Salary)
    // ==========================================
    /// <inheritdoc />
    public async Task<List<SalaryDto>> GetSalariesAsync(long employeeId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        return await _context.Salaries
            .AsNoTracking()
            .Where(s => s.EmployeeId == employeeId)
            .OrderByDescending(s => s.FromDate)
            .Select(s => new SalaryDto(
                s.EmployeeId,
                s.Amount,
                s.FromDate,
                s.ToDate,
                s.ToDate == Salary.ActiveToDate || s.ToDate >= today
            ))
            .ToListAsync(cancellationToken);
    }
    
    /// <inheritdoc />
    public async Task<SalaryDto?> GetCurrentSalaryAsync(long employeeId, CancellationToken cancellationToken = default)
    {
        var salary = await _context.Salaries
            .AsNoTracking()
            .FirstOrDefaultAsync(s => 
                s.EmployeeId == employeeId && 
                s.ToDate == Salary.ActiveToDate, 
                cancellationToken);

        if (salary == null) return null;

        return new SalaryDto(salary.EmployeeId, salary.Amount, salary.FromDate, salary.ToDate, true);
    }

    /// <inheritdoc />
    public async Task<Salary> AssignSalaryAsync(long employeeId, CreateSalaryDto dto, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        // 1. Закрываем текущую активную зарплату
        var currentSalary = await _context.Salaries
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.ToDate == Salary.ActiveToDate, cancellationToken);

        if (currentSalary != null)
        {
            currentSalary.ToDate = dto.FromDate.AddDays(-1);
        }

        // 2. Создаём новую
        var newSalary = new Salary
        {
            EmployeeId = employeeId,
            Amount = dto.Amount,
            FromDate = dto.FromDate,
            ToDate = Salary.ActiveToDate
        };

        _context.Salaries.Add(newSalary);
        await _context.SaveChangesAsync(cancellationToken);

        return newSalary;
    }

    /// <inheritdoc />
    public async Task<Salary?> UpdateSalaryAsync(long employeeId, DateOnly fromDate, UpdateSalaryDto dto, CancellationToken cancellationToken = default)
    {
        var salary = await _context.Salaries
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.FromDate == fromDate, cancellationToken);

        if (salary == null) return null;

        // Обновляем сумму (и toDate, если передан)
        salary.Amount = dto.Amount;
        if (dto.ToDate.HasValue)
        {
            salary.ToDate = dto.ToDate.Value;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return salary;
    }

    /// <inheritdoc />
    public async Task<bool> CloseSalaryAsync(long employeeId, DateOnly fromDate, CancellationToken cancellationToken = default)
    {
        var salary = await _context.Salaries
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.FromDate == fromDate, cancellationToken);

        if (salary == null) return false;

        var today = DateOnly.FromDateTime(DateTime.Now);
        if (salary.ToDate < today && salary.ToDate != Salary.ActiveToDate)
        {
            return false; // Уже закрыта
        }

        salary.ToDate = today;
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
