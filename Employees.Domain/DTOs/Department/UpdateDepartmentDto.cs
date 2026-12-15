using System.ComponentModel.DataAnnotations;

namespace Employees.Domain.DTOs.Department;

/// <summary>
/// DTO для обновления названия департамента.
/// </summary>
public record UpdateDepartmentDto(
    [Required(ErrorMessage = "Название департамента обязательно")]
    [MaxLength(40, ErrorMessage = "Название департамента должно содержать не более 40 символов")]
    [MinLength(1, ErrorMessage = "Название департамента должно содержать хотя бы 1 символ")]
    string Name
);