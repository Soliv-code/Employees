using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs;

namespace Employees.Application;

public interface IDepartmentRepository
{
    /// <summary>
    /// Получение всех подразделений
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<DepartmentDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Получение списка подразделений с пагинацией.
    /// </summary>
    /// <param name="query">Параметры пагинации: номер страницы и размер выборки.</param>
    /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
    /// <returns>Результат пагинации, содержащий список подразделений и метаданные (общее количество, текущая страница, размер страницы, общее число страниц).</returns>
    Task<PagedResult<DepartmentDto>> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получение подразделения по Id
    /// </summary>
    /// <param name="id">Id в формате string</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<Department?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

}
