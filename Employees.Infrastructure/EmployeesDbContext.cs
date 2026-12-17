using Employees.Domain;
using Microsoft.EntityFrameworkCore;

namespace Employees.Infrastructure;

public class EmployeesDbContext : DbContext
{
    public EmployeesDbContext(DbContextOptions options) : base(options)
    {
    }

    // Работаем с Entity, а не с DTO! DTO будут на уровне репозитория.
    public DbSet<Department> Departments { get; set; } = null!;

    // 🔥 ДОБАВЛЕНО: DbSet для Employee
    public DbSet<Employee> Employees { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 🔥 КРИТИЧЕСКИ ВАЖНО: Регистрируем PostgreSQL ENUM тип, чтобы Npgsql знал о его существовании
        modelBuilder.HasPostgresEnum<EmployeeGender>("employees", "employee_gender");

        // ==========================================
        // Конфигурация Department (без изменений)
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
        // 🔥 ДОБАВЛЕНО: Конфигурация Employee
        // ==========================================
        modelBuilder.Entity<Employee>(entity =>
        {
            // 1. Имя таблицы и схема
            entity.ToTable("employee", "employees");

            // 2. Первичный ключ
            entity.HasKey(e => e.Id);

            // 3. Маппинг полей в точном соответствии с DDL
            entity.Property(e => e.Id)
                  .HasColumnName("id")
                  .HasColumnType("int8"); // int8 в БД = long в C#

            entity.Property(e => e.BirthDate)
                  .HasColumnName("birth_date")
                  .HasColumnType("date");

            entity.Property(e => e.FirstName)
                  .HasColumnName("first_name")
                  .HasColumnType("varchar")
                  .HasMaxLength(14);

            entity.Property(e => e.LastName)
                  .HasColumnName("last_name")
                  .HasColumnType("varchar")
                  .HasMaxLength(16);

            // 🔥 ИСПРАВЛЕНО: Убрали .HasConversion<string>()
            // Именно он заставлял EF Core отправлять значение как TEXT, 
            // а не как employee_gender. Теперь Npgsql сам работает с enum напрямую.
            entity.Property(e => e.Gender)
                  .HasColumnName("gender")
                  .HasColumnType("employee_gender");

            entity.Property(e => e.HireDate)
                  .HasColumnName("hire_date")
                  .HasColumnType("date");
        });
    }
}