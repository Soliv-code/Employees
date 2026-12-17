namespace Employees.Domain;

public class Title
{
    public long EmployeeId { get; set; }

    public string TitleName { get; set; } = null!;

    public DateOnly FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    // Навигационное свойство
    public virtual Employee? Employee { get; set; }
}
