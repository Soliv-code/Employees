/*
using System.ComponentModel.DataAnnotations;

namespace Employees.Domain.DTOs.Title;

/// <summary>
/// DTO для исправления ошибки в записи о должности.
/// Разрешено только для текущей активной должности.
/// </summary>
public record UpdateTitleDto(
    [Required(ErrorMessage = "Название должности обязательно")]
    [MaxLength(50, ErrorMessage = "Название должности не должно превышать 50 символов")]
    [MinLength(1, ErrorMessage = "Название должности должно содержать хотя бы 1 символ")]
    string TitleName,

    [Required(ErrorMessage = "Дата начала обязательна")]
    DateOnly FromDate,

    DateOnly? ToDate
);
*/