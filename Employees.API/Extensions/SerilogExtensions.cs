using Serilog;
using Serilog.Events;

namespace Employees.API.Extensions;

public static class SerilogExtensions
{
    /// <summary>
    /// Настраивает Serilog с записью в консоль и Seq
    /// </summary>
    public static WebApplicationBuilder AddSerilog(this WebApplicationBuilder builder)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            // 🔇 Гасим болтовню ASP.NET Core в консоли и Seq
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.Seq("http://localhost:5341")
            .CreateLogger();

        builder.Host.UseSerilog();
        return builder;
    }
}
