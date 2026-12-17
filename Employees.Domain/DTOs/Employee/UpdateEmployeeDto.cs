using System.ComponentModel.DataAnnotations;

namespace Employees.Domain.DTOs.Employee;

/// <summary>
/// DTO для обновления существующего сотрудника.
/// </summary>
public record UpdateEmployeeDto(
    [Required(ErrorMessage = "Дата рождения обязательна")]
    DateOnly BirthDate,

    [Required(ErrorMessage = "Имя обязательно")]
    [MaxLength(14, ErrorMessage = "Имя не должно превышать 14 символов")]
    [MinLength(1, ErrorMessage = "Имя должно содержать хотя бы 1 символ")]
    string FirstName,

    [Required(ErrorMessage = "Фамилия обязательна")]
    [MaxLength(16, ErrorMessage = "Фамилия не должна превышать 16 символов")]
    [MinLength(1, ErrorMessage = "Фамилия должна содержать хотя бы 1 символ")]
    string LastName,

    [Required(ErrorMessage = "Пол обязателен")]
    [RegularExpression(@"^(M|F)$", ErrorMessage = "Пол должен быть 'M' (мужской) или 'F' (женский)")]
    string Gender,

    [Required(ErrorMessage = "Дата найма обязательна")]
    DateOnly HireDate
);