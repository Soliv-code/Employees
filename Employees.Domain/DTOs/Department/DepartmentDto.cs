namespace Employees.Domain.DTOs.Department;

public record DepartmentDto(
    string Id,   // В БД это "d001" (bpchar)
    string Name  // В БД это dept_name (varchar)
);
