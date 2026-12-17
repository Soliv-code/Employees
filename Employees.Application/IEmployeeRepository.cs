using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs.Employee;

namespace Employees.Application;

public interface IEmployeeRepository
{
    /// <summary>
    /// Получение списка сотрудников с пагинацией.
    /// </summary>
    /// <param name="query">Параметры пагинации: номер страницы и размер выборки.</param>
    /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
    /// <returns>Результат пагинации, содержащий список подразделений и метаданные (общее количество, текущая страница, размер страницы, общее число страниц).</returns>
    Task<PagedResult<EmployeeDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получение сотрудника по Id
    /// </summary>
    /// <param name="id">в формате long.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns></returns>
    Task<Employee?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Создание нового сотрудника
    /// </summary>
    Task<Employee> CreateAsync(Employee employee, CancellationToken cancellationToken = default);


    /// <summary>
    /// Обновление существующего сотрудника
    /// </summary>
    Task<Employee?> UpdateAsync(long id, Employee employee, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаление сотрудника по Id
    /// </summary>
    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default);
}
