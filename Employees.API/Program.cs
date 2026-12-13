using Employees.API.Middleware;
using Employees.Application;
using Employees.Infrastructure;
using Employees.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

// Устанавливаем кодировку UTF8 для отображения emoji в консоли
Console.OutputEncoding = System.Text.Encoding.UTF8;


var builder = WebApplication.CreateBuilder(args);

// Регистрируем DbContext с провайдером PostgreSQL
builder.Services.AddDbContext<EmployeesDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Регистрируем репозиторий (Scoped = один экземпляр на HTTP-запрос)
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();

builder.Services.AddControllers();

// Регистрируем обработчик и поддержку Problem Details
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Swagger:
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// ВАЖНО: UseExceptionHandler() должен идти ОЧЕНЬ рано, до UseRouting, UseAuthorization и т.д.
app.UseExceptionHandler();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
