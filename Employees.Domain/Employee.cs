using System.Text.Json.Serialization;

namespace Employees.Domain;

public class Employee
{
    public long Id { get; set; }  // int8 в PostgreSQL = long в C#
    public DateOnly BirthDate { get; set; }
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EmployeeGender Gender { get; set; }
    public DateOnly HireDate { get; set; }

    // Навигационное свойство для Title (Должность)
    public virtual ICollection<Title> Titles { get; set; } = [];
    // Навигационное свойство для Salary (Запрплатка)
    public virtual ICollection<Salary> Salaries { get; set; } = [];
    public virtual ICollection<DepartmentEmployee> DepartmentEmployees { get; set; } = [];
    public virtual ICollection<DepartmentManager> DepartmentManagers { get; set; } = [];
}