using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs.Department;

namespace Employees.Application;

public interface IDepartmentRepository
{
    /// <summary>
    /// Получение всех подразделений
    /// </summary>
    /// <returns></returns>
    Task<IEnumerable<DepartmentDto>?> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Получение списка подразделений с пагинацией.
    /// </summary>
    /// <param name="query">Параметры пагинации: номер страницы и размер выборки.</param>
    /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
    /// <returns>Результат пагинации, содержащий список подразделений и метаданные (общее количество, текущая страница, размер страницы, общее число страниц).</returns>
    Task<PagedResult<DepartmentDto>?> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получение подразделения по Id
    /// </summary>
    /// <param name="id">Id в формате string.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns></returns>
    Task<Department?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Находит подразделение по названию.
    /// </summary>
    /// <param name="deptName">Название подразделения.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Подразделение, если найдено; иначе null.</returns>
    Task<Department?> GetByNameAsync(string deptName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Создаёт новое подразделение в базе данных.
    /// </summary>
    /// <param name="department">Объект подразделения для создания.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Созданное подразделение с заполненным идентификатором.</returns>
    Task<Department> CreateAsync(Department department, CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет данные существующего подразделения.
    /// </summary>
    /// <param name="department">Обновляемый объект подразделения.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Обновлённое подразделение.</returns>
    Task<Department> UpdateAsync(Department department, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаляет подразделение из базы данных.
    /// </summary>
    /// <param name="department">Подразделение для удаления.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    Task DeleteAsync(Department department, CancellationToken cancellationToken = default);


}
