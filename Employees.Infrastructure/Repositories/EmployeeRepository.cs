using Employees.Application;
using Employees.Application.Common;
using Employees.Application.Services;
using Employees.Domain;
using Employees.Domain.Common;
using Employees.Domain.DTOs.Department;
using Employees.Domain.DTOs.Employee;
using Employees.Domain.DTOs.Salary;
using Employees.Domain.DTOs.Title;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Employees.Infrastructure.Repositories;

public class EmployeeRepository(
    EmployeesDbContext _context, 
    ICacheService _cacheService) : IEmployeeRepository
{
    // ============================================
    // Методы для управления сотруднками (Employee)
    // ============================================
    /// <summary>
    /// Получает пагинированный список сотрудников из БД (без кэша).
    /// Вызывается из GetPagedAsync при cache miss.
    /// </summary>
    private async Task<PagedResult<EmployeeDto>> GetPagedFromDbAsync(
        PaginationQuery query,
        CancellationToken cancellationToken)
    {
        // 1. Считаем общее количество записей (аналог SELECT COUNT(*) FROM employees)
        var totalCount = await _context.Employees.CountAsync(cancellationToken);

        // 2. Вычисляем, сколько записей нужно пропустить (OFFSET)
        // Если Page = 1, то offset = 0. Если Page = 2 и PageSize = 5, то offset = 5.
        var offset = (query.Page - 1) * query.PageSize;

        // 3. Получаем срез данных (аналог ORDER BY ... OFFSET @offset FETCH NEXT @pageSize ROWS ONLY)
        var items = await _context.Employees
            .AsNoTracking()
            .OrderBy(e => e.Id)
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
                    .FirstOrDefault(),
                e.Salaries.Where(s => s.ToDate == Salary.ActiveToDate)
                    .Select(s => s.Amount)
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
    public async Task<PagedResult<EmployeeDto>?> GetPagedAsync(
        PaginationQuery query, 
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"employees:page:{query.Page}:size:{query.PageSize}";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)  // 🔥 Короче TTL, чем для GetById
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => GetPagedFromDbAsync(query, cancellationToken),
            options );
    }

    /// <inheritdoc />
    public async Task<Result<EmployeeDto>> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"employee:{id}";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        };

        // Лямбда теперь возвращает Result<EmployeeDto>, а не EmployeeDto?
        var result = await _cacheService.GetOrSetAsync(
            cacheKey,
            async () =>
            {
                // Твоя оригинальная проекция в DTO (сохраняем!)
                var dto = await _context.Employees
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
                                .FirstOrDefault(),
                        e.Salaries.Where(s => s.ToDate == Salary.ActiveToDate)
                                .Select(s => s.Amount)
                                .FirstOrDefault()
                    ))
                    .FirstOrDefaultAsync(cancellationToken);

                // Обёртываем в Result внутри лямбды кэша
                if (dto is null)
                {
                    return Result<EmployeeDto>.Failure(
                        Error.NotFound("Employee.NotFound", $"Employee with id '{id}' does not exist")
                    );
                }

                return Result<EmployeeDto>.Success(dto);
            },
            options);

        return result;
    }

    /// <inheritdoc />
    public async Task<Result<EmployeeDto>> CreateAsync(Employee employee, CancellationToken cancellationToken = default)
    {
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(cancellationToken);
        // После сохранения получаем полный DTO (с CurrentTitle и CurrentAmount)
        var dto = await _context.Employees
            .AsNoTracking()
            .Where(e => e.Id == employee.Id)
            .Select(e => new EmployeeDto(
                e.Id,
                e.BirthDate,
                e.FirstName,
                e.LastName,
                e.Gender.ToString(),
                e.HireDate,
                e.Titles.Where(t => t.ToDate == Title.ActiveToDate)
                        .Select(t => t.TitleName)
                        .FirstOrDefault(),
                e.Salaries.Where(s => s.ToDate == Salary.ActiveToDate)
                        .Select(s => s.Amount)
                        .FirstOrDefault()
            ))
            .FirstOrDefaultAsync(cancellationToken);
        
        // Чекаем dto и если null дергаем Internal (добавил с badrequest)
        if (dto is null)
            return Result<EmployeeDto>.Failure(
                Error.Internal("Employee.CreateFailed", $"Failed to create employee with id '{employee.Id}'")
            );

        return Result<EmployeeDto>.Success(dto);
    }

    /// <inheritdoc />
    public async Task<Result<EmployeeDto>> UpdateAsync(long id, Employee employee, CancellationToken cancellationToken = default)
    {
        var existing = await _context.Employees.FindAsync(new object[] { id }, cancellationToken);

        if (existing is null)
        {
            return Result<EmployeeDto>.Failure(
                Error.NotFound("Employee.NotFound", $"Employee with id '{id}' does not exist")
            );
        }

        // Обновляем поля существующей сущности
        existing.BirthDate = employee.BirthDate;
        existing.FirstName = employee.FirstName;
        existing.LastName = employee.LastName;
        existing.Gender = employee.Gender;
        existing.HireDate = employee.HireDate;

        await _context.SaveChangesAsync(cancellationToken);

        // Возвращаем полный DTO после обновления
        var dto = await _context.Employees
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
                        .FirstOrDefault(),
                e.Salaries.Where(s => s.ToDate == Salary.ActiveToDate)
                        .Select(s => s.Amount)
                        .FirstOrDefault()
            ))
            .FirstOrDefaultAsync(cancellationToken);

        if (dto is null)
        {
            return Result<EmployeeDto>.Failure(
                Error.Internal("Employee.UpdateFailed", $"Failed to retrieve updated employee with id '{id}'")
            );
        }

        return Result<EmployeeDto>.Success(dto);
    }

    /// <inheritdoc />
    public async Task<Result> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        
        var employee = await _context.Employees.FindAsync([id], cancellationToken);


        if (employee is null)
            return Result.Failure(
                Error.NotFound("Employee.NotFound", $"Employee with id '{id}' does not exist")
            );

        _context.Employees.Remove( employee );
        await _context.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }


    /// <inheritdoc />
    public async Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default)
        => await _context.Employees.CountAsync(cancellationToken);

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

    // ==========================================
    // Методы для управления зарплатой (Salary)
    // ==========================================
    /// <inheritdoc />
    public async Task<List<SalaryDto>> GetSalariesAsync(long employeeId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"employee:{employeeId}:salaries";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _context.Salaries
                .AsNoTracking()
                .Where(s => s.EmployeeId == employeeId)
                .OrderByDescending(s => s.FromDate)
                .Select(s => new SalaryDto(
                    s.EmployeeId,
                    s.Amount,
                    s.FromDate,
                    s.ToDate,
                    s.ToDate == Salary.ActiveToDate || s.ToDate >= DateOnly.FromDateTime(DateTime.Now)
                ))
                .ToListAsync(cancellationToken),
            options) ?? new List<SalaryDto>();
    }

    /// <inheritdoc />
    public async Task<SalaryDto?> GetCurrentSalaryAsync(long employeeId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"employee:{employeeId}:current-salary";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _context.Salaries
                .AsNoTracking()
                .Where(s => s.EmployeeId == employeeId && s.ToDate == Salary.ActiveToDate)
                .Select(s => new SalaryDto(
                    s.EmployeeId,
                    s.Amount,
                    s.FromDate,
                    s.ToDate,
                    true
                ))
                .FirstOrDefaultAsync(cancellationToken),
            options);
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

    // ====================================================
    // Методы для управления связями (DepartmentEmployee)
    // ====================================================
    /// <inheritdoc />
    public async Task<List<DepartmentEmployeeDto>> GetDepartmentEmployeesAsync(
        long employeeId, 
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"employee:{employeeId}:departments";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _context.DepartmentEmployees
                .AsNoTracking()
                .Where(de => de.EmployeeId == employeeId)
                .OrderByDescending(de => de.FromDate)
                .Select(de => new DepartmentEmployeeDto(
                    de.EmployeeId,
                    de.DepartmentId,
                    de.FromDate,
                    de.ToDate,
                    de.ToDate == DepartmentEmployee.ActiveToDate || de.ToDate >= DateOnly.FromDateTime(DateTime.Now)
                ))
                .ToListAsync(cancellationToken),
            options) ?? new List<DepartmentEmployeeDto>();
    }
    /// <inheritdoc />
    public async Task<DepartmentEmployeeDto?> GetCurrentDepartmentEmployeeAsync(
        long employeeId, 
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"employee:{employeeId}:current-department";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _context.DepartmentEmployees
                .AsNoTracking()
                .Where(de => de.EmployeeId == employeeId && de.ToDate == DepartmentEmployee.ActiveToDate)
                .Select(de => new DepartmentEmployeeDto(
                    de.EmployeeId,
                    de.DepartmentId,
                    de.FromDate,
                    de.ToDate,
                    true
                ))
                .FirstOrDefaultAsync(cancellationToken),
            options);
    }
    /// <inheritdoc />
    public async Task<DepartmentEmployee> AssignDepartmentEmployeeAsync(long employeeId, CreateDepartmentEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        var current = await _context.DepartmentEmployees
            .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.ToDate == DepartmentEmployee.ActiveToDate, cancellationToken);

        if (current != null)
           current.ToDate = dto.FromDate.AddDays(-1);

        var newDe = new DepartmentEmployee
        {
            EmployeeId = employeeId,
            DepartmentId = dto.DepartmentId,
            FromDate = dto.FromDate,
            ToDate = DepartmentEmployee.ActiveToDate
        };

        _context.DepartmentEmployees.Add(newDe);
        await _context.SaveChangesAsync(cancellationToken);

        return newDe;
    }
    /// <inheritdoc />
    public async Task<DepartmentEmployee?> UpdateDepartmentEmployeeAsync(long employeeId, UpdateDepartmentEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        var de = await _context.DepartmentEmployees
            .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.ToDate == DepartmentEmployee.ActiveToDate, cancellationToken);

        if (de == null) return null;

        de.DepartmentId = dto.DepartmentId;
        if (dto.ToDate.HasValue)
        {
            de.ToDate = dto.ToDate.Value;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return de;
    }
    /// <inheritdoc />
    public async Task<bool> CloseDepartmentEmployeeAsync(long employeeId, CancellationToken cancellationToken = default)
    {
        var de = await _context.DepartmentEmployees
            .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.ToDate == DepartmentEmployee.ActiveToDate, cancellationToken);

        if (de == null) return false;

        de.ToDate = DateOnly.FromDateTime(DateTime.Now);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }

    // ====================================================
    // Методы для управления связями (DepartmentManager)
    // ====================================================
    /// <inheritdoc />
    public async Task<List<DepartmentManagerDto>> GetDepartmentManagersAsync(
        long employeeId, 
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"employee:{employeeId}:managed-departments";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _context.DepartmentManagers
                .AsNoTracking()
                .Where(dm => dm.EmployeeId == employeeId)
                .OrderByDescending(dm => dm.FromDate)
                .Select(dm => new DepartmentManagerDto(
                    dm.EmployeeId,
                    dm.DepartmentId,
                    dm.FromDate,
                    dm.ToDate,
                    dm.ToDate == DepartmentManager.ActiveToDate || dm.ToDate >= DateOnly.FromDateTime(DateTime.Now)
                ))
                .ToListAsync(cancellationToken),
            options) ?? new List<DepartmentManagerDto>();
    }
    /// <inheritdoc />
    public async Task<DepartmentManagerDto?> GetCurrentDepartmentManagerAsync(
        long employeeId, 
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"employee:{employeeId}:current-manager";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _context.DepartmentManagers
                .AsNoTracking()
                .Where(dm => dm.EmployeeId == employeeId && dm.ToDate == DepartmentManager.ActiveToDate)
                .Select(dm => new DepartmentManagerDto(
                    dm.EmployeeId,
                    dm.DepartmentId,
                    dm.FromDate,
                    dm.ToDate,
                    true
                ))
                .FirstOrDefaultAsync(cancellationToken),
            options);
    }
    /// <inheritdoc />
    public async Task<DepartmentManager> AssignDepartmentManagerAsync(long employeeId, CreateDepartmentManagerDto dto, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);

        var current = await _context.DepartmentManagers
            .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.ToDate == DepartmentManager.ActiveToDate, cancellationToken);

        if (current != null)
        {
            current.ToDate = dto.FromDate.AddDays(-1);
        }

        var newDm = new DepartmentManager
        {
            EmployeeId = employeeId,
            DepartmentId = dto.DepartmentId,
            FromDate = dto.FromDate,
            ToDate = DepartmentManager.ActiveToDate
        };

        _context.DepartmentManagers.Add(newDm);
        await _context.SaveChangesAsync(cancellationToken);

        return newDm;
    }
    /// <inheritdoc />
    public async Task<DepartmentManager?> UpdateDepartmentManagerAsync(long employeeId, UpdateDepartmentManagerDto dto, CancellationToken cancellationToken = default)
    {
        var dm = await _context.DepartmentManagers
            .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.ToDate == DepartmentManager.ActiveToDate, cancellationToken);

        if (dm == null) return null;

        dm.DepartmentId = dto.DepartmentId;
        if (dto.ToDate.HasValue)
        {
            dm.ToDate = dto.ToDate.Value;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return dm;
    }
    /// <inheritdoc />
    public async Task<bool> CloseDepartmentManagerAsync(long employeeId, CancellationToken cancellationToken = default)
    {
        var dm = await _context.DepartmentManagers
            .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.ToDate == DepartmentManager.ActiveToDate, cancellationToken);

        if (dm == null) return false;

        dm.ToDate = DateOnly.FromDateTime(DateTime.Now);
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }

}
