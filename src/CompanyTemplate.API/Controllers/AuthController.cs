using Asp.Versioning;
using CompanyTemplate.API.Filters;
using CompanyTemplate.Core.DTOs;
using CompanyTemplate.Core.DTOs.Auth;
using CompanyTemplate.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CompanyTemplate.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ICurrentUserAccessor _currentUser;

    public AuthController(IAuthService authService, ICurrentUserAccessor currentUser)
    {
        _authService = authService;
        _currentUser = currentUser;
    }

    [HttpPost("login")]
    [AllowAnonymous] // Justified: Public entry point for authentication
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var sourceIp = HttpContext.Connection.RemoteIpAddress?.ToString();

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiError.Validation("Validation failed", "", correlationId));
        }

        var result = await _authService.LoginAsync(request, sourceIp, correlationId);
        if (result == null)
        {
            return Unauthorized(ApiError.Unauthorized(correlationId));
        }

        return Ok(ApiResponse<LoginResponse>.Ok(result, correlationId));
    }

    [HttpPost("register")]
    [AllowAnonymous] // Justified: Public registration endpoint
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiError.Validation("Validation failed", "", correlationId));
        }

        var success = await _authService.RegisterAsync(request, correlationId);
        if (!success)
        {
            return Conflict(ApiError.Conflict("A user with this email address already exists.", correlationId));
        }

        return Ok(ApiResponse<string>.Ok("User registered successfully.", correlationId));
    }

    [HttpPost("refresh-token")]
    [AllowAnonymous] // Justified: Token refreshing uses an opaque token itself, doesn't require JWT bearer
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiError.Validation("Validation failed", "", correlationId));
        }

        var result = await _authService.RefreshTokenAsync(request, correlationId);
        if (result == null)
        {
            return BadRequest(ApiError.Validation("Invalid or expired refresh token.", "refreshToken", correlationId));
        }

        return Ok(ApiResponse<LoginResponse>.Ok(result, correlationId));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var userId = _currentUser.UserId;

        if (!userId.HasValue)
        {
            return Unauthorized(ApiError.Unauthorized(correlationId));
        }

        var success = await _authService.LogoutAsync(userId.Value, correlationId);
        if (!success)
        {
            return BadRequest(ApiError.Validation("Unable to logout.", "", correlationId));
        }

        return Ok(ApiResponse<string>.Ok("Logged out successfully.", correlationId));
    }
}
