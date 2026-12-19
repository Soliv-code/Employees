using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.DTOs.Department;
using Employees.Domain.DTOs.Employee;
using Employees.Domain.DTOs.Salary;
using Employees.Domain.DTOs.Title;

namespace Employees.Application;

public interface IEmployeeRepository
{

    // ==========================================
    // Методы для управления сотруднками (Employee)
    // ==========================================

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
    Task<EmployeeDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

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

    // ==========================================
    // Методы для управления должностями (Title)
    // ==========================================
    
    /// <summary>
    /// Получить всю историю должностей сотрудника.
    /// </summary>
    Task<List<TitleDto>> GetTitlesAsync(long employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить только текущую активную должность.
    /// </summary>
    Task<TitleDto?> GetCurrentTitleAsync(long employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Назначить новую должность (автоматически закрывает предыдущую).
    /// </summary>
    Task<Title> AssignTitleAsync(long employeeId, CreateTitleDto dto, CancellationToken cancellationToken = default);

    /// Метод закоментирован, т.к. тяжёлая операция которая дублирует DELETE + POST
    /// А для SolftDelete нужно переделывать схему, а мы делаем это всё на тестовых данных!
    /// 
    /// <summary>
    /// Исправить ошибку в записи (только для активных/недавних записей).
    /// </summary>
    // Task<Title?> UpdateTitleAsync(long employeeId, DateOnly fromDate, UpdateTitleDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Снять должность (устанавливает to_date).
    /// </summary>
    Task<bool> CloseTitleAsync(long employeeId, DateOnly fromDate, CancellationToken cancellationToken = default);

    // ==========================================
    // Методы для управления зарплатой (Salary)
    // ==========================================

    /// <summary>
    /// Получить всю историю зарплат сотрудника, отсортированную от новой к старой.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Список DTO зарплат с флагом IsActive.</returns>
    Task<List<SalaryDto>> GetSalariesAsync(long employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить только текущую активную зарплату сотрудника (где ToDate = 9999-01-01).
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>DTO текущей зарплаты, либо null если активная запись не найдена.</returns>
    Task<SalaryDto?> GetCurrentSalaryAsync(long employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Назначить новую зарплату сотруднику.
    /// Автоматически закрывает предыдущую активную запись (ставит ToDate = FromDate новой - 1 день).
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="dto">DTO с суммой зарплаты и датой начала.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Созданная сущность зарплаты.</returns>
    Task<Salary> AssignSalaryAsync(long employeeId, CreateSalaryDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновить сумму текущей зарплаты сотрудника (физический UPDATE).
    /// В отличие от Title, поле Amount не входит в составной первичный ключ, поэтому прямое обновление возможно.
    /// Опционально позволяет вручную установить ToDate для досрочного закрытия записи.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="fromDate">Дата начала записи, которую нужно обновить.</param>
    /// <param name="dto">DTO с новой суммой и опциональной датой окончания.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Обновлённая сущность зарплаты, либо null если запись не найдена.</returns>
    Task<Salary?> UpdateSalaryAsync(long employeeId, DateOnly fromDate, UpdateSalaryDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Закрыть запись о зарплате (установить ToDate = текущая дата).
    /// Запись не удаляется физически, а архивируется для сохранения истории.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="fromDate">Дата начала записи, которую нужно закрыть.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>true если запись была закрыта, false если не найдена или уже закрыта.</returns>
    Task<bool> CloseSalaryAsync(long employeeId, DateOnly fromDate, CancellationToken cancellationToken = default);

    // ====================================================
    // Методы для управления связями (DepartmentEmployee)
    // ====================================================
    Task<List<DepartmentEmployeeDto>> GetDepartmentEmployeesAsync(long employeeId, CancellationToken cancellationToken = default);
    Task<DepartmentEmployeeDto?> GetCurrentDepartmentEmployeeAsync(long employeeId, CancellationToken cancellationToken = default);
    Task<DepartmentEmployee> AssignDepartmentEmployeeAsync(long employeeId, CreateDepartmentEmployeeDto dto, CancellationToken cancellationToken = default);
    Task<DepartmentEmployee?> UpdateDepartmentEmployeeAsync(long employeeId, UpdateDepartmentEmployeeDto dto, CancellationToken cancellationToken = default);
    Task<bool> CloseDepartmentEmployeeAsync(long employeeId, CancellationToken cancellationToken = default);

    // ===================================================
    // Методы для управления связями (DepartmentManager)
    // ===================================================
    Task<List<DepartmentManagerDto>> GetDepartmentManagersAsync(long employeeId, CancellationToken cancellationToken = default);
    Task<DepartmentManagerDto?> GetCurrentDepartmentManagerAsync(long employeeId, CancellationToken cancellationToken = default);
    Task<DepartmentManager> AssignDepartmentManagerAsync(long employeeId, CreateDepartmentManagerDto dto, CancellationToken cancellationToken = default);
    Task<DepartmentManager?> UpdateDepartmentManagerAsync(long employeeId, UpdateDepartmentManagerDto dto, CancellationToken cancellationToken = default);
    Task<bool> CloseDepartmentManagerAsync(long employeeId, CancellationToken cancellationToken = default);

}
