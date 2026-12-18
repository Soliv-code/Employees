namespace Employees.Domain.DTOs.Salary;

public record SalaryDto(
    long EmployeeId,
    long Amount,
    DateOnly FromDate,
    DateOnly ToDate,
    bool IsActive
);
