using Employees.Application;
using Employees.Application.Common;
using Employees.Application.Exceptions;
using Employees.Domain;
using Employees.Domain.DTOs;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Employees.Infrastructure.Repositories;

public class DepartmentRepository(EmployeesDbContext _context) : IDepartmentRepository
{
    /// <inheritdoc />
    public async Task<IEnumerable<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken = default)
        => await _context.Departments.Select(d => new DepartmentDto(d.Id, d.DeptName)).ToListAsync(cancellationToken);
    
    /// <inheritdoc />
    public async Task<PagedResult<DepartmentDto>> GetPagedAsync(
        PaginationQuery query, 
        CancellationToken cancellationToken = default)
    {
        // 1. Считаем общее количество записей (аналог SELECT COUNT(*) FROM department)
        var totalCount = await _context.Departments.CountAsync(cancellationToken);

        // 2. Вычисляем, сколько записей нужно пропустить (OFFSET)
        // Если Page = 1, то offset = 0. Если Page = 2 и PageSize = 5, то offset = 5.
        var offset = (query.Page - 1) * query.PageSize;

        // 3. Получаем срез данных (аналог ORDER BY ... OFFSET @offset FETCH NEXT @pageSize ROWS ONLY)
        var items = await _context.Departments
            .OrderBy(d => d.Id) // ⚠️ ВАЖНО: для пагинации ВСЕГДА нужна явная сортировка!
            .Skip(offset)
            .Take(query.PageSize)
            .Select(d => new DepartmentDto(d.Id, d.DeptName)) // Маппим в DTO прямо в SQL
            .ToListAsync(cancellationToken);

        // 4. Собираем объект результата
        return new PagedResult<DepartmentDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    
    /// <inheritdoc />
    public async Task<Department?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        => await _context.Departments.FindAsync([id], cancellationToken);

    /// <inheritdoc />
    public async Task<Department?> GetByNameAsync(string deptName, CancellationToken cancellationToken = default)
        => await _context.Departments.FirstOrDefaultAsync(d => d.DeptName == deptName, cancellationToken);

    /// <inheritdoc />
    public async Task<Department> CreateAsync(Department department, CancellationToken cancellationToken = default)
    {
        _context.Departments.Add(department);
        await _context.SaveChangesAsync(cancellationToken);
        return department;
    }

    /// <inheritdoc />
    public async Task<Department> UpdateAsync(Department department, CancellationToken cancellationToken = default)
    {
        _context.Departments.Update(department);
        await _context.SaveChangesAsync(cancellationToken);
        return department;
    }

    public async Task DeleteAsync(Department department, CancellationToken cancellationToken = default)
    {
        _context.Departments.Remove(department);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
