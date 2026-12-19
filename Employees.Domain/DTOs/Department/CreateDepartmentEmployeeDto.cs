using System.ComponentModel.DataAnnotations;

namespace Employees.Domain.DTOs.Department;

public record CreateDepartmentEmployeeDto(
    [Required(ErrorMessage = "Department ID is required")]
    [MaxLength(4, ErrorMessage = "Department ID must be 4 characters")]
    string DepartmentId,

    [Required(ErrorMessage = "From date is required")]
    DateOnly FromDate
);