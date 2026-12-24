using Employees.Application.Common;
using Employees.Domain;
using Employees.Domain.Common;
using Employees.Domain.DTOs.Department;
using Employees.Domain.DTOs.Employee;
using Employees.Domain.DTOs.Salary;
using Employees.Domain.DTOs.Title;

namespace Employees.Application;

public interface IEmployeeRepository
{

    // =================================================================================
    // Методы для управления сотруднками (Employee)
    // =================================================================================

    /// <summary>
    /// Получение списка сотрудников с пагинацией.
    /// </summary>
    /// <param name="query">Параметры пагинации: номер страницы и размер выборки.</param>
    /// <param name="cancellationToken">Токен отмены асинхронной операции.</param>
    /// <returns>Результат пагинации, содержащий список подразделений и метаданные (общее количество, текущая страница, размер страницы, общее число страниц).</returns>
    Task<PagedResult<EmployeeDto>?> GetPagedAsync(PaginationQuery query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получение сотрудника по Id
    /// </summary>
    /// <param name="id">в формате long.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns></returns>
    // Task<EmployeeDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    // Теперть используем магию и кайфы .NET 11!
    Task<Result<EmployeeDto>> GetByIdAsync(long id, CancellationToken cancellationToken = default);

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


    /// <summary>
    /// Получает общее количество сотрудников (для вычисления последней страницы).
    /// </summary>
    Task<int> GetTotalCountAsync(CancellationToken cancellationToken = default);

    // =================================================================================
    // Методы для управления должностями (Title)
    // =================================================================================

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

    // =================================================================================
    // Методы для управления зарплатой (Salary)
    // =================================================================================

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

    // =================================================================================
    // Методы для управления связями сотрудника с департаментами (DepartmentEmployee)
    // =================================================================================

    /// <summary>
    /// Получает полную историю назначений сотрудника в департаменты, отсортированную от новых к старым.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Список <see cref="DepartmentEmployeeDto"/> со всеми назначениями сотрудника.</returns>
    /// <remarks>
    /// Возвращает как активные, так и архивные записи. 
    /// Активные записи имеют <c>ToDate = 9999-01-01</c> и <c>IsActive = true</c>.
    /// </remarks>
    Task<List<DepartmentEmployeeDto>> GetDepartmentEmployeesAsync(long employeeId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получает текущее активное назначение сотрудника в департамент.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>
    /// Текущее назначение в виде <see cref="DepartmentEmployeeDto"/>, 
    /// или <c>null</c>, если сотрудник не назначен ни в один департамент.
    /// </returns>
    /// <remarks>
    /// Активное назначение определяется по <c>ToDate = DepartmentEmployee.ActiveToDate (9999-01-01)</c>.
    /// У сотрудника может быть только одно активное назначение одновременно.
    /// </remarks>
    Task<DepartmentEmployeeDto?> GetCurrentDepartmentEmployeeAsync(long employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Назначает сотрудника в новый департамент. Автоматически закрывает предыдущее активное назначение.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="dto">DTO с данными назначения: <see cref="CreateDepartmentEmployeeDto.DepartmentId"/> и <see cref="CreateDepartmentEmployeeDto.FromDate"/>.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Созданная запись <see cref="DepartmentEmployee"/> с установленным <c>ToDate = ActiveToDate</c>.</returns>
    /// <remarks>
    /// Если у сотрудника уже есть активное назначение (ToDate = 9999-01-01), оно будет закрыто:
    /// <c>ToDate</c> предыдущей записи устанавливается в <c>FromDate - 1 день</c>.
    /// Это обеспечивает непрерывность истории без пересечений.
    /// </remarks>
    Task<DepartmentEmployee> AssignDepartmentEmployeeAsync(long employeeId, CreateDepartmentEmployeeDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет текущее активное назначение сотрудника в департамент.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="dto">DTO с новыми данными: <see cref="UpdateDepartmentEmployeeDto.DepartmentId"/> и опциональный <see cref="UpdateDepartmentEmployeeDto.ToDate"/>.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>
    /// Обновлённая запись <see cref="DepartmentEmployee"/>, 
    /// или <c>null</c>, если активное назначение не найдено.
    /// </returns>
    /// <remarks>
    /// Поскольку составной PK <c>(EmployeeId, DepartmentId)</c> не включает <c>FromDate</c>, 
    /// обновление выполняется напрямую через UPDATE, без DELETE+INSERT.
    /// Если <c>ToDate</c> передан в DTO — запись будет закрыта на указанную дату.
    /// </remarks>
    Task<DepartmentEmployee?> UpdateDepartmentEmployeeAsync(long employeeId, UpdateDepartmentEmployeeDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Закрывает текущее активное назначение сотрудника в департамент (мягкое удаление).
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>
    /// <c>true</c>, если назначение было успешно закрыто; 
    /// <c>false</c>, если активное назначение не найдено или уже закрыто.
    /// </returns>
    /// <remarks>
    /// Устанавливает <c>ToDate = текущая дата</c> для активной записи.
    /// Запись сохраняется в истории для аудита и отчётности.
    /// </remarks>
    Task<bool> CloseDepartmentEmployeeAsync(long employeeId, CancellationToken cancellationToken = default);

    // =================================================================================
    // Методы для управления назначениями менеджеров департаментов (DepartmentManager)
    // =================================================================================

    /// <summary>
    /// Получает полную историю назначений сотрудника на роль менеджера департаментов, отсортированную от новых к старым.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Список <see cref="DepartmentManagerDto"/> со всеми назначениями менеджера.</returns>
    /// <remarks>
    /// Возвращает как активные, так и архивные записи. 
    /// Отдельная таблица <c>department_manager</c> используется потому, что роль менеджера 
    /// имеет семантическое отличие от обычного сотрудника (права, обязанности, отчётность).
    /// </remarks>
    Task<List<DepartmentManagerDto>> GetDepartmentManagersAsync(long employeeId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получает текущее активное назначение сотрудника на роль менеджера департамента.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>
    /// Текущее назначение в виде <see cref="DepartmentManagerDto"/>, 
    /// или <c>null</c>, если сотрудник не является менеджером ни одного департамента.
    /// </returns>
    /// <remarks>
    /// Активное назначение определяется по <c>ToDate = DepartmentManager.ActiveToDate (9999-01-01)</c>.
    /// Сотрудник может одновременно быть менеджером только одного департамента (бизнес-ограничение).
    /// </remarks>
    Task<DepartmentManagerDto?> GetCurrentDepartmentManagerAsync(long employeeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Назначает сотрудника на роль менеджера департамента. Автоматически закрывает предыдущее активное назначение.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="dto">DTO с данными назначения: <see cref="CreateDepartmentManagerDto.DepartmentId"/> и <see cref="CreateDepartmentManagerDto.FromDate"/>.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Созданная запись <see cref="DepartmentManager"/> с установленным <c>ToDate = ActiveToDate</c>.</returns>
    /// <remarks>
    /// Если у сотрудника уже есть активное назначение менеджера, оно будет закрыто:
    /// <c>ToDate</c> предыдущей записи устанавливается в <c>FromDate - 1 день</c>.
    /// Это обеспечивает непрерывность истории без пересечений.
    /// </remarks>
    Task<DepartmentManager> AssignDepartmentManagerAsync(long employeeId, CreateDepartmentManagerDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновляет текущее активное назначение сотрудника на роль менеджера департамента.
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="dto">DTO с новыми данными: <see cref="UpdateDepartmentManagerDto.DepartmentId"/> и опциональный <see cref="UpdateDepartmentManagerDto.ToDate"/>.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>
    /// Обновлённая запись <see cref="DepartmentManager"/>, 
    /// или <c>null</c>, если активное назначение не найдено.
    /// </returns>
    /// <remarks>
    /// Поскольку составной PK <c>(EmployeeId, DepartmentId)</c> не включает <c>FromDate</c>, 
    /// обновление выполняется напрямую через UPDATE, без DELETE+INSERT.
    /// Если <c>ToDate</c> передан в DTO — запись будет закрыта на указанную дату.
    /// </remarks>
    Task<DepartmentManager?> UpdateDepartmentManagerAsync(long employeeId, UpdateDepartmentManagerDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Закрывает текущее активное назначение сотрудника на роль менеджера департамента (мягкое удаление).
    /// </summary>
    /// <param name="employeeId">Идентификатор сотрудника.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>
    /// <c>true</c>, если назначение было успешно закрыто; 
    /// <c>false</c>, если активное назначение не найдено или уже закрыто.
    /// </returns>
    /// <remarks>
    /// Устанавливает <c>ToDate = текущая дата</c> для активной записи.
    /// Запись сохраняется в истории для аудита и отчётности.
    /// Используется при снятии сотрудника с руководящей должности.
    /// </remarks>
    Task<bool> CloseDepartmentManagerAsync(long employeeId, CancellationToken cancellationToken = default);

}
