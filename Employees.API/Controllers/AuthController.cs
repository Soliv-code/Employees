using Employees.Domain.DTOs.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Employees.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Tags("🛠 Dev Tools")]
public class AuthController(
    IConfiguration _configuration,
    IHttpClientFactory _httpClientFactory) : ControllerBase
{
    // ============================================
    // PUBLIC ENDPOINTS
    // ============================================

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
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { error = "invalid_request", error_description = "Username and password are required" });
        }

        var clientSecret = GetClientSecret();
        if (clientSecret is null)
            return StatusCode(500, new { error = "server_error", error_description = "ClientSecret не настроен" });

        using var httpClient = _httpClientFactory.CreateClient("Keycloak");

        var requestContent = BuildTokenRequest(
            grantType: "password",
            username: request.Username,
            password: request.Password,
            clientSecret: clientSecret);

        return await PostTokenRequest(httpClient, requestContent);
    }

    /// <summary>
    /// Инвалидировать refresh token (завершить сессию в Keycloak)
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new { error = "invalid_request", error_description = "RefreshToken is required" });
        }

        var clientSecret = GetClientSecret();
        if (clientSecret is null)
            return StatusCode(500, new { error = "server_error", error_description = "ClientSecret не настроен" });

        using var httpClient = _httpClientFactory.CreateClient("Keycloak");

        var requestContent = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", "employees-api"),
            new KeyValuePair<string, string>("client_secret", clientSecret),
            new KeyValuePair<string, string>("refresh_token", request.RefreshToken)
        });

        var response = await httpClient.PostAsync("logout", requestContent);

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
    /// Обновить access token через refresh token
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return BadRequest(new { error = "invalid_request", error_description = "RefreshToken is required" });
        }

        var clientSecret = GetClientSecret();
        if (clientSecret is null)
            return StatusCode(500, new { error = "server_error", error_description = "ClientSecret не настроен" });

        using var httpClient = _httpClientFactory.CreateClient("Keycloak");

        var requestContent = BuildTokenRequest(
            grantType: "refresh_token",
            refreshToken: request.RefreshToken,
            clientSecret: clientSecret);

        return await PostTokenRequest(httpClient, requestContent);
    }

    /// <summary>
    /// Получить JWT токен для тестов (только для admin)
    /// </summary>
    /// <remarks>
    /// Обращается к Keycloak и возвращает access_token.
    /// Скопируйте значение 'access_token' из ответа и используйте его в кнопке 'Authorize' сверху.
    /// Доступно только пользователям с ролью admin.
    /// </remarks>
    [HttpPost("get-token")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(string), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(string), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetToken()
    {
        var clientSecret = GetClientSecret();
        if (clientSecret is null)
            return Problem("ClientSecret не настроен. Проверь User Secrets или appsettings.json", statusCode: 500);

        using var httpClient = _httpClientFactory.CreateClient("Keycloak");

        var requestContent = BuildTokenRequest(
            grantType: "password",
            username: "testuser",
            password: "ILyaoff12345@_",
            clientSecret: clientSecret);

        return await PostTokenRequest(httpClient, requestContent);
    }

    // ============================================
    // PRIVATE HELPERS
    // ============================================

    /// <summary>
    /// Получает ClientSecret из конфигурации. Возвращает null, если не настроен.
    /// </summary>
    private string? GetClientSecret()
    {
        return _configuration["Keycloak:ClientSecret"];
    }

    /// <summary>
    /// Формирует FormUrlEncodedContent для запроса к Keycloak token endpoint.
    /// </summary>
    private static FormUrlEncodedContent BuildTokenRequest(
        string grantType,
        string? username = null,
        string? password = null,
        string? refreshToken = null,
        string? clientSecret = null)
    {
        var parameters = new List<KeyValuePair<string, string>>
        {
            new("grant_type", grantType),
            new("client_id", "employees-api")
        };

        if (!string.IsNullOrEmpty(clientSecret))
            parameters.Add(new("client_secret", clientSecret));

        if (!string.IsNullOrEmpty(username))
            parameters.Add(new("username", username));

        if (!string.IsNullOrEmpty(password))
            parameters.Add(new("password", password));

        if (!string.IsNullOrEmpty(refreshToken))
            parameters.Add(new("refresh_token", refreshToken));

        return new FormUrlEncodedContent(parameters);
    }

    /// <summary>
    /// Отправляет запрос на token endpoint и возвращает результат.
    /// </summary>
    private static async Task<IActionResult> PostTokenRequest(
        HttpClient httpClient,
        FormUrlEncodedContent requestContent)
    {
        var response = await httpClient.PostAsync("token", requestContent);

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
        return new ContentResult
        {
            Content = jsonResponse,
            ContentType = "application/json",
            StatusCode = StatusCodes.Status200OK
        };
    }
}