namespace Employees.Domain;

public class Employee
{
    public long Id { get; set; }  // int8 в PostgreSQL = long в C#
    public DateOnly BirthDate { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public EmployeeGender Gender { get; set; }
    public DateOnly HireDate { get; set; }
}