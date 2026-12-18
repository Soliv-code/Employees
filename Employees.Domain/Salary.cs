namespace Employees.Domain;

public class Salary
{
    // Константа для активной записи
    public static readonly DateOnly ActiveToDate = new(9999, 1, 1);

    public long EmployeeId { get; set; }
    public long Amount { get; set; } // int8 в БД = long в C#
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; } // NOT NULL в БД!

    public virtual Employee? Employee { get; set; }
}
