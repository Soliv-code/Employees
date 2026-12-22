namespace Employees.Domain.DTOs.Auth;

public record LoginRequest(
    string Username, 
    string Password
);
