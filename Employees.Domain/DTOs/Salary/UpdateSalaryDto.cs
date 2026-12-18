using System.ComponentModel.DataAnnotations;

namespace Employees.Domain.DTOs.Salary;

public record UpdateSalaryDto(
    [Required(ErrorMessage = "Сумма зарплаты обязательна")]
    [Range(1, long.MaxValue, ErrorMessage = "Сумма должна быть положительной")]
    long Amount,

    DateOnly? ToDate // Опционально: если нужно вручную закрыть запись раньше срока
);