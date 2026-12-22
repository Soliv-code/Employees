using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text.Json;

namespace Employees.API.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddKeycloakAuthentication(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        var keycloakSection = configuration.GetSection("Keycloak");

        // ЯВНОЕ ИЗВЛЕЧЕНИЕ С ЗАЩИТОЙ ОТ NULL (Fail Fast)
        var authority = keycloakSection["Authority"]
            ?? throw new InvalidOperationException("Keycloak:Authority не настроен в конфигурации!");

        var metadataAddress = keycloakSection["MetadataAddress"]
            ?? throw new InvalidOperationException("Keycloak:MetadataAddress не настроен в конфигурации!");

        var audience = keycloakSection["Audience"]
            ?? throw new InvalidOperationException("Keycloak:Audience не настроен в конфигурации!");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opt =>
            {
                opt.Authority = authority;
                opt.Audience = audience;
                opt.RequireHttpsMetadata = keycloakSection.GetValue<bool>("RequireHttpsMetadata");
                opt.MetadataAddress = metadataAddress;

                // Критично для Keycloak: отключаем переименование claim'ов
                opt.MapInboundClaims = false;

                opt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = authority,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateIssuerSigningKey = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                opt.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                        logger.LogError(context.Exception, "❌ [JWT] Ошибка валидации токена: {Message}", context.Exception.Message);
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
                        var userId = context.Principal?.FindFirst("sub")?.Value;
                        var username = context.Principal?.FindFirst("preferred_username")?.Value;
                        logger.LogInformation("✅ [JWT] Токен успешно валидирован! User: {Username} (ID: {UserId})", username, userId);

                        // 🔥 ИЗВЛЕКАЕМ РОЛИ ИЗ realm_access (специфика Keycloak)
                        var realmAccessClaim = context.Principal?.FindFirst("realm_access");
                        if (realmAccessClaim is not null)
                        {
                            using var json = JsonDocument.Parse(realmAccessClaim.Value);
                            if (json.RootElement.TryGetProperty("roles", out var rolesElement)
                                && rolesElement.ValueKind == JsonValueKind.Array)
                            {
                                foreach (var role in rolesElement.EnumerateArray())
                                {
                                    var roleValue = role.GetString();
                                    if (!string.IsNullOrEmpty(roleValue))
                                    {
                                        context.Principal!.AddIdentity(new ClaimsIdentity(new[]
                                        {
                                            new Claim(ClaimTypes.Role, roleValue)
                                        }));
                                    }
                                }
                            }
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        // 👇 ПОЛИТИКИ + ГЛОБАЛЬНАЯ ЗАЩИТА
        services.AddAuthorization(options =>
        {
            // Fallback: всё, где нет явного атрибута, требует аутентификации
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            // Политика: HR или Admin (управление персоналом и справочниками)
            options.AddPolicy("HrOrAdmin", policy =>
                policy.RequireRole("hr", "admin"));

            // Политика: только Admin (если появится эксклюзивный функционал)
            options.AddPolicy("AdminOnly", policy =>
                policy.RequireRole("admin"));
        });

        return services;
    }
}