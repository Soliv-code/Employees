namespace Employees.Domain.DTOs.Department;

public record DepartmentManagerDto(
    long EmployeeId,
    string DepartmentId,
    DateOnly FromDate,
    DateOnly ToDate,
    bool IsActive
);