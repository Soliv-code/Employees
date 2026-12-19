namespace Employees.Domain;

public class DepartmentEmployee
{
    public static readonly DateOnly ActiveToDate = new(9999, 1, 1);

    public long EmployeeId { get; set; }
    public string DepartmentId { get; set; } = null!;
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }

    public virtual Employee? Employee { get; set; }
    public virtual Department? Department { get; set; }
}