namespace Employees.Domain;

public class Department
{
    public string Id { get; set; } = null!;      // bpchar(4) -> string (например, "d001")
    public string DeptName { get; set; } = null!; // varchar(40) -> string
}