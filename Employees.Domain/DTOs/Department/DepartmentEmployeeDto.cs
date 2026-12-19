namespace Employees.Domain.DTOs.Department;

public record DepartmentEmployeeDto(
    long EmployeeId,
    string DepartmentId,
    DateOnly FromDate,
    DateOnly ToDate,
    bool IsActive
);