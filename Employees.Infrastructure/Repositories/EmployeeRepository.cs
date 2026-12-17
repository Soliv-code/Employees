using Employees.Application;
using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs.Employee;
using Microsoft.EntityFrameworkCore;

namespace Employees.Infrastructure.Repositories;

public class EmployeeRepository(EmployeesDbContext _context) : IEmployeeRepository
{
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
                e.HireDate)).ToListAsync(cancellationToken);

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
    public async Task<Employee?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => await _context.Employees.FindAsync([id], cancellationToken);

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
}
