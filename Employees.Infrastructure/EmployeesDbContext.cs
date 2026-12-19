using Employees.Domain;
using Microsoft.EntityFrameworkCore;

namespace Employees.Infrastructure;

public class EmployeesDbContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<Department> Departments { get; set; } = null!;
    public DbSet<Employee> Employees { get; set; } = null!;
    public DbSet<Title> Titles { get; set; } = null!;
    public DbSet<Salary> Salaries { get; set; } = null!;
    public DbSet<DepartmentEmployee> DepartmentEmployees { get; set; } = null!;
    public DbSet<DepartmentManager> DepartmentManagers { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 🔥 КРИТИЧЕСКИ ВАЖНО: Регистрируем PostgreSQL ENUM тип, чтобы Npgsql знал о его существовании
        modelBuilder.HasPostgresEnum<EmployeeGender>("employees", "employee_gender");

        // ==========================================
        // Конфигурация Department
        // ==========================================
        modelBuilder.Entity<Department>(entity =>
        {
            entity.ToTable("department", "employees");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id)
                  .HasColumnName("id")
                  .HasColumnType("bpchar")
                  .HasMaxLength(4);

            entity.Property(e => e.DeptName)
                  .HasColumnName("dept_name")
                  .HasColumnType("varchar")
                  .HasMaxLength(40);
        });

        // ==========================================
        // Конфигурация Employee
        // ==========================================
        modelBuilder.Entity<Employee>(entity =>
        {
            // 1. Имя таблицы и схема
            entity.ToTable("employee", "employees");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("id").HasColumnType("int8");
            entity.Property(e => e.BirthDate).HasColumnName("birth_date").HasColumnType("date");
            entity.Property(e => e.FirstName).HasColumnName("first_name").HasColumnType("varchar").HasMaxLength(14);
            entity.Property(e => e.LastName).HasColumnName("last_name").HasColumnType("varchar").HasMaxLength(16);
            entity.Property(e => e.Gender).HasColumnName("gender").HasColumnType("employee_gender");
            entity.Property(e => e.HireDate).HasColumnName("hire_date").HasColumnType("date");
        });

        // ==========================================
        // Конфигурация Title (Темпоральная таблица)
        // ==========================================
        modelBuilder.Entity<Title>(entity =>
        {
            entity.ToTable("title", "employees");

            // Составной первичный ключ
            entity.HasKey(e => new { e.EmployeeId, e.TitleName, e.FromDate });

            entity.Property(e => e.EmployeeId)
                  .HasColumnName("employee_id")
                  .HasColumnType("int8");

            // 🔥 Маппинг TitleName на колонку "title" в БД
            entity.Property(e => e.TitleName)
                  .HasColumnName("title")
                  .HasColumnType("varchar")
                  .HasMaxLength(50);

            entity.Property(e => e.FromDate)
                  .HasColumnName("from_date")
                  .HasColumnType("date");

            entity.Property(e => e.ToDate)
                  .HasColumnName("to_date")
                  .HasColumnType("date");

            // Связь с Employee
            entity.HasOne(d => d.Employee)
                  .WithMany(p => p.Titles)
                  .HasForeignKey(d => d.EmployeeId)
                  .HasConstraintName("titles_ibfk_1");
        });

        // ==========================================
        // Конфигурация Salary
        // ==========================================
        modelBuilder.Entity<Salary>(entity =>
        {
            entity.ToTable("salary", "employees");
            entity.HasKey(e => new { e.EmployeeId, e.FromDate });

            entity.Property(e => e.EmployeeId).HasColumnName("employee_id").HasColumnType("int8");
            entity.Property(e => e.Amount).HasColumnName("amount").HasColumnType("int8");
            entity.Property(e => e.FromDate).HasColumnName("from_date").HasColumnType("date");
            entity.Property(e => e.ToDate).HasColumnName("to_date").HasColumnType("date"); // NOT NULL handled by C# type

            entity.HasOne(d => d.Employee)
                  .WithMany(p => p.Salaries)
                  .HasForeignKey(d => d.EmployeeId)
                  .HasConstraintName("salaries_ibfk_1");
        });



        modelBuilder.Entity<DepartmentEmployee>(entity =>
        {
            entity.ToTable("department_employee", "employees");
            entity.HasKey(e => new { e.EmployeeId, e.DepartmentId });
            entity.HasIndex(e => e.DepartmentId, "idx_16982_dept_no");

            entity.Property(e => e.EmployeeId).HasColumnName("employee_id").HasColumnType("int8");
            entity.Property(e => e.DepartmentId).HasColumnName("department_id").HasColumnType("bpchar").HasMaxLength(4).IsFixedLength();
            entity.Property(e => e.FromDate).HasColumnName("from_date").HasColumnType("date");
            entity.Property(e => e.ToDate).HasColumnName("to_date").HasColumnType("date");

            entity.HasOne(d => d.Employee)
                  .WithMany(p => p.DepartmentEmployees)
                  .HasForeignKey(d => d.EmployeeId)
                  .HasConstraintName("dept_emp_ibfk_1");

            entity.HasOne(d => d.Department)
                  .WithMany(p => p.DepartmentEmployees)
                  .HasForeignKey(d => d.DepartmentId)
                  .HasConstraintName("dept_emp_ibfk_2");
        });

        modelBuilder.Entity<DepartmentManager>(entity =>
        {
            entity.ToTable("department_manager", "employees");
            entity.HasKey(e => new { e.EmployeeId, e.DepartmentId });
            entity.HasIndex(e => e.DepartmentId, "idx_16985_dept_no");

            entity.Property(e => e.EmployeeId).HasColumnName("employee_id").HasColumnType("int8");
            entity.Property(e => e.DepartmentId).HasColumnName("department_id").HasColumnType("bpchar").HasMaxLength(4).IsFixedLength();
            entity.Property(e => e.FromDate).HasColumnName("from_date").HasColumnType("date");
            entity.Property(e => e.ToDate).HasColumnName("to_date").HasColumnType("date");

            entity.HasOne(d => d.Employee)
                  .WithMany(p => p.DepartmentManagers)
                  .HasForeignKey(d => d.EmployeeId)
                  .HasConstraintName("dept_manager_ibfk_1");

            entity.HasOne(d => d.Department)
                  .WithMany(p => p.DepartmentManagers)
                  .HasForeignKey(d => d.DepartmentId)
                  .HasConstraintName("dept_manager_ibfk_2");
        });

    }

}