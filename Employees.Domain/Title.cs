namespace Employees.Domain;

public class Title
{
    // Константа для активной (незакрытой) должности
    public static readonly DateOnly ActiveToDate = new(9999, 1, 1);

    public long EmployeeId { get; set; }

    public string TitleName { get; set; } = null!;

    public DateOnly FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    // Навигационное свойство
    public virtual Employee? Employee { get; set; }
}
