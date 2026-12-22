using Employees.Domain.DTOs.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("🛠 Dev Tools")]
public class AuthController(IConfiguration _configuration) : ControllerBase
{
    /// <summary>
    /// Боевой login endpoint - принимает логин/пароль от клиента
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        // Валидация входных данных
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "invalid_request", error_description = "Username and password are required" });
        }

        var clientSecret = _configuration["Keycloak:ClientSecret"];
        if (string.IsNullOrEmpty(clientSecret))
        {
            return StatusCode(500, new { error = "server_error", error_description = "ClientSecret не настроен" });
        }

        using var httpClient = new HttpClient();

        var internalUrl = _configuration["Keycloak:InternalUrl"] ?? "http://localhost:8080/realms/employees";
        var tokenUrl = $"{internalUrl}/protocol/openid-connect/token";

        var requestContent = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("grant_type", "password"),
            new KeyValuePair<string, string>("client_id", "employees-api"),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("username", request.Username),
            new KeyValuePair<string, string>("password", request.Password)
        });

        var response = await httpClient.PostAsync(tokenUrl, requestContent);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            return new ContentResult
            {
                Content = errorText,
                ContentType = "application/json",
                StatusCode = (int)response.StatusCode
            };
        }

        var jsonResponse = await response.Content.ReadAsStringAsync();
        return Content(jsonResponse, "application/json");
    }


    /// <summary>
    /// Инвалидировать refresh token (завершить сессию в Keycloak)
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous] // access к этому моменту может быть уже протухшим
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new { error = "invalid_request", error_description = "RefreshToken is required" });
        }

        var clientSecret = _configuration["Keycloak:ClientSecret"];
        if (string.IsNullOrEmpty(clientSecret))
        {
            return StatusCode(500, new { error = "server_error", error_description = "ClientSecret не настроен" });
        }

        using var httpClient = new HttpClient();
        var internalUrl = _configuration["Keycloak:InternalUrl"] ?? "http://localhost:8080/realms/employees";
        var logoutUrl = $"{internalUrl}/protocol/openid-connect/logout";

        var requestContent = new FormUrlEncodedContent(new[]
        {
        new KeyValuePair<string, string>("client_id", "employees-api"),
        new KeyValuePair<string, string>("client_secret", clientSecret),
        new KeyValuePair<string, string>("refresh_token", request.RefreshToken)
    });

        var response = await httpClient.PostAsync(logoutUrl, requestContent);

        // Keycloak возвращает 204 No Content при успехе
        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            return new ContentResult
            {
                Content = errorText,
                ContentType = "application/json",
                StatusCode = (int)response.StatusCode
            };
        }

        return NoContent();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        var clientSecret = _configuration["Keycloak:ClientSecret"];
        if (string.IsNullOrEmpty(clientSecret))
        {
            return StatusCode(500, new { error = "server_error" });
        }

        using var httpClient = new HttpClient();
        var internalUrl = _configuration["Keycloak:InternalUrl"] ?? "http://localhost:8080/realms/employees";
        var tokenUrl = $"{internalUrl}/protocol/openid-connect/token";

        var requestContent = new FormUrlEncodedContent(new[]
        {
        new KeyValuePair<string, string>("grant_type", "refresh_token"),
        new KeyValuePair<string, string>("client_id", "employees-api"),
        new KeyValuePair<string, string>("client_secret", clientSecret),
        new KeyValuePair<string, string>("refresh_token", request.RefreshToken)
    });

        var response = await httpClient.PostAsync(tokenUrl, requestContent);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            return new ContentResult
            {
                Content = errorText,
                ContentType = "application/json",
                StatusCode = (int)response.StatusCode
            };
        }

        var jsonResponse = await response.Content.ReadAsStringAsync();
        return Content(jsonResponse, "application/json");
    }

    /// <summary>
    /// Получить JWT токен для тестов
    /// </summary>
    /// <remarks>
    /// Обращается к Keycloak и возвращает access_token. 
    /// Скопируйте значение 'access_token' из ответа и используйте его в кнопке 'Authorize' сверху.
    /// Работает только в режиме Development!
    /// </remarks>
    [HttpPost("get-token")]
    [AllowAnonymous] // ← Добавь это
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetToken()
    {
        var clientSecret = _configuration["Keycloak:ClientSecret"];
        if (string.IsNullOrEmpty(clientSecret))
        {
            return Problem("ClientSecret не настроен. Проверь User Secrets или appsettings.json", statusCode: 500);
        }

        using var httpClient = new HttpClient();

        var internalUrl = _configuration["Keycloak:InternalUrl"] ?? "http://localhost:8080/realms/employees";
        var tokenUrl = $"{internalUrl}/protocol/openid-connect/token";

        var requestContent = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("grant_type", "password"),
            new KeyValuePair<string, string>("client_id", "employees-api"),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("username", "testuser"),
            new KeyValuePair<string, string>("password", "ILyaoff12345@_")
        });

        var response = await httpClient.PostAsync(tokenUrl, requestContent);

        if (!response.IsSuccessStatusCode)
        {
            var errorText = await response.Content.ReadAsStringAsync();
            return new ContentResult
            {
                Content = errorText,
                ContentType = "application/json",
                StatusCode = (int)response.StatusCode
            };
        }

        var jsonResponse = await response.Content.ReadAsStringAsync();
        return Content(jsonResponse, "application/json");
    }


}
