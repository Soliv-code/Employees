using Employees.API.Extensions;
using Employees.API.Middleware;
using Employees.Application;
using Employees.Infrastructure;
using Employees.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

// Устанавливаем кодировку UTF8 для отображения emoji в консоли
Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = WebApplication.CreateBuilder(args);

// ========================================================
// РЕГИСТРАЦИЯ ЗАВИСИМОСТЕЙ (DI)
// ========================================================
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// ========================================================
// HTTP-PIPELINE
// ========================================================
var app = builder.Build();

// ========================================================
// SWAGGER (ПРОСТОЙ И РАБОЧИЙ)
// ========================================================
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();