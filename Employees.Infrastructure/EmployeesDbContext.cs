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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // 🔥 КРИТИЧЕСКИ ВАЖНО: Указываем схему "employees", а не дефолтную "public"
        modelBuilder.Entity<Department>(entity =>
        {
            // 1. Имя таблицы и схема
            entity.ToTable("department", "employees");

            // 2. Первичный ключ
            entity.HasKey(e => e.Id);

            // 3. Маппинг поля Id (в БД это bpchar(4))
            entity.Property(e => e.Id)
                  .HasColumnName("id")
                  .HasColumnType("bpchar")
                  .HasMaxLength(4);

            // 4. Маппинг поля DeptName (в БД это dept_name varchar(40))
            entity.Property(e => e.DeptName)
                  .HasColumnName("dept_name")
                  .HasColumnType("varchar")
                  .HasMaxLength(40);
        });
    }
}
