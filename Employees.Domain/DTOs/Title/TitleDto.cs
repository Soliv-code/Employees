namespace Employees.Domain.DTOs.Title;

/// <summary>
/// DTO для представления данных о должности в ответах API.
/// </summary>
public record TitleDto(
    long EmployeeId,
    string TitleName,
    DateOnly FromDate,
    DateOnly? ToDate,
    bool IsActive // true если to_date == null или в будущем
);
