using System.ComponentModel.DataAnnotations;

namespace Employees.Domain.DTOs.Department;

public record CreateDepartmentDto(
    [Required(ErrorMessage = "ID департамента обязателен")]
    [MaxLength(4, ErrorMessage = "ID департамента должен содержать не более 4 символов")]
    [MinLength(1, ErrorMessage = "ID департамента должен содержать хотя бы 1 символ")]
    string Id,

    [Required(ErrorMessage = "Название департамента обязательно")]
    [MaxLength(40, ErrorMessage = "Название департамента должно содержать не более 40 символов")]
    [MinLength(1, ErrorMessage = "Название департамента должно содержать хотя бы 1 символ")]
    string Name
);
