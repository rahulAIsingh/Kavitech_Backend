using CompanyTemplate.Core.DTOs.Auth;

namespace CompanyTemplate.Core.Interfaces;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, string? sourceIp, string? correlationId);
    
    Task<bool> RegisterAsync(RegisterRequest request, string? correlationId);
    
    Task<LoginResponse?> RefreshTokenAsync(RefreshTokenRequest request, string? correlationId);
    
    Task<bool> LogoutAsync(int userId, string? correlationId);
}
