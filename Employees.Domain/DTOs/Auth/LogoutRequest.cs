namespace Employees.Domain.DTOs.Auth;

public record LogoutRequest(
    string RefreshToken
);
