using Employees.Application;
using Employees.Application.Common;
using Employees.Application.Services;
using Employees.Domain;
using Employees.Domain.DTOs.Department;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Employees.Infrastructure.Repositories;

public class DepartmentRepository(
    EmployeesDbContext _context,
    ICacheService _cacheService) : IDepartmentRepository
{
    /// <inheritdoc />
    public async Task<IEnumerable<DepartmentDto>?> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var cacheKey = "departments:all";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _context.Departments
                .AsNoTracking()
                .Select(d => new DepartmentDto(d.Id, d.DeptName))
                .ToListAsync(cancellationToken),
            options);
    }

    /// <inheritdoc />
    public async Task<PagedResult<DepartmentDto>?> GetPagedAsync(
        PaginationQuery query,
        CancellationToken cancellationToken = default)
    {
        var cacheKey = $"departments:page:{query.Page}:size:{query.PageSize}";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => GetPagedFromDbAsync(query, cancellationToken),
            options);
    }

    /// <summary>
    /// Получает пагинированный список департаментов из БД (без кэша).
    /// Вызывается из GetPagedAsync при cache miss.
    /// </summary>
    private async Task<PagedResult<DepartmentDto>> GetPagedFromDbAsync(
        PaginationQuery query,
        CancellationToken cancellationToken)
    {
        var totalCount = await _context.Departments.CountAsync(cancellationToken);
        var offset = (query.Page - 1) * query.PageSize;

        var items = await _context.Departments
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .Skip(offset)
            .Take(query.PageSize)
            .Select(d => new DepartmentDto(d.Id, d.DeptName))
            .ToListAsync(cancellationToken);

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
    {
        var cacheKey = $"department:{id}";
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15)
        };

        return await _cacheService.GetOrSetAsync(
            cacheKey,
            () => _context.Departments.FindAsync([id], cancellationToken).AsTask()!,
            options);
    }

    /// <inheritdoc />
    public async Task<Department?> GetByNameAsync(string deptName, CancellationToken cancellationToken = default)
        => await _context.Departments.FirstOrDefaultAsync(d => d.DeptName == deptName, cancellationToken);

    /// <inheritdoc />
    public async Task<Department> CreateAsync(Department department, CancellationToken cancellationToken = default)
    {
        _context.Departments.Add(department);
        await _context.SaveChangesAsync(cancellationToken);

        // 🔥 Инвалидация кэша
        await _cacheService.RemoveByPrefixAsync("departments:");

        return department;
    }

    /// <inheritdoc />
    public async Task<Department> UpdateAsync(Department department, CancellationToken cancellationToken = default)
    {
        _context.Departments.Update(department);
        await _context.SaveChangesAsync(cancellationToken);

        // 🔥 Инвалидация кэша конкретного департамента + списков
        await _cacheService.RemoveAsync($"department:{department.Id}");
        await _cacheService.RemoveByPrefixAsync("departments:");

        return department;
    }

    public async Task DeleteAsync(Department department, CancellationToken cancellationToken = default)
    {
        _context.Departments.Remove(department);
        await _context.SaveChangesAsync(cancellationToken);

        // 🔥 Инвалидация кэша конкретного департамента + списков
        await _cacheService.RemoveAsync($"department:{department.Id}");
        await _cacheService.RemoveByPrefixAsync("departments:");
    }
}