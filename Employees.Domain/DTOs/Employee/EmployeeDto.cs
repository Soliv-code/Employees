namespace Employees.Domain.DTOs.Employee;

/// <summary>
/// DTO для представления данных сотрудника в ответах API.
/// </summary>
public record EmployeeDto(
    long Id,
    DateOnly BirthDate,
    string FirstName,
    string LastName,
    string Gender, // "M" или "F"
    DateOnly HireDate,
    string? CurrentTitle,
    long? CurrentAmount
);
