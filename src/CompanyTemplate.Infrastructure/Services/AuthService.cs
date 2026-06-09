using CompanyTemplate.Core.DTOs.Auth;
using CompanyTemplate.Core.Entities.Auth;
using CompanyTemplate.Core.Interfaces;
using CompanyTemplate.Core.Models;
using CompanyTemplate.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CompanyTemplate.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IPermissionEvaluator _permissionEvaluator;
    private readonly IConfigResolver _configResolver;
    private readonly IAuditWriter _auditWriter;
    private readonly ITenantContext _tenantContext;

    public AuthService(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        JwtTokenService jwtTokenService,
        IPermissionEvaluator permissionEvaluator,
        IConfigResolver configResolver,
        IAuditWriter auditWriter,
        ITenantContext tenantContext)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _permissionEvaluator = permissionEvaluator;
        _configResolver = configResolver;
        _auditWriter = auditWriter;
        _tenantContext = tenantContext;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, string? sourceIp, string? correlationId)
    {
        var tenantId = _tenantContext.TenantId;

        // 1. Look up user by email
        // SQL Server handles case-insensitive collation by default, so we don't use ToLower() (Rule 99)
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null)
        {
            await WriteLoginAuditAsync(Guid.Empty, request.Email, "USER.LOGIN_FAILURE", "FAILURE", "User not found", sourceIp, correlationId);
            return null;
        }

        // 2. Check for Account Lockout
        var maxFailedAttemptsVal = await _configResolver.GetAsync<int>("AUTH_MAX_FAILED_ATTEMPTS");
        var maxFailedAttempts = maxFailedAttemptsVal == 0 ? 5 : maxFailedAttemptsVal;

        var lockoutMinutesVal = await _configResolver.GetAsync<int>("AUTH_LOCKOUT_MINUTES");
        var lockoutMinutes = lockoutMinutesVal == 0 ? 15 : lockoutMinutesVal;

        if (user.LockedUntilUtc.HasValue && user.LockedUntilUtc.Value > DateTime.UtcNow)
        {
            await WriteLoginAuditAsync(user.TenantId, user.Email, "USER.LOGIN_FAILURE", "FAILURE", "Account locked", sourceIp, correlationId);
            return null;
        }

        // 3. Verify password
        var isPasswordValid = _passwordHasher.Verify(request.Password, user.PasswordHash);

        if (!isPasswordValid)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= maxFailedAttempts)
            {
                user.LockedUntilUtc = DateTime.UtcNow.AddMinutes(lockoutMinutes);
                user.AccountStatus = "TempLocked";
                
                await _context.SaveChangesAsync();
                
                await WriteLoginAuditAsync(user.TenantId, user.Email, "USER.LOCKOUT", "SUCCESS", "Account auto-locked due to failed attempts", sourceIp, correlationId);
            }
            else
            {
                await _context.SaveChangesAsync();
                await WriteLoginAuditAsync(user.TenantId, user.Email, "USER.LOGIN_FAILURE", "FAILURE", "Invalid password", sourceIp, correlationId);
            }

            return null;
        }

        // 4. Handle successful login
        user.FailedLoginAttempts = 0;
        user.LockedUntilUtc = null;
        if (user.AccountStatus == "TempLocked" || user.AccountStatus == "Pending")
        {
            user.AccountStatus = "Active";
        }
        user.LastLoginAtUtc = DateTime.UtcNow;

        // Generate Refresh Token
        var refreshToken = _jwtTokenService.GenerateRefreshToken();
        var refreshTokenExpiryDaysVal = await _configResolver.GetAsync<int>("AUTH_REFRESH_TOKEN_EXPIRY_DAYS");
        var refreshTokenExpiryDays = refreshTokenExpiryDaysVal == 0 ? 7 : refreshTokenExpiryDaysVal;
        
        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiresAtUtc = DateTime.UtcNow.AddDays(refreshTokenExpiryDays);

        await _context.SaveChangesAsync();

        // 5. Get user roles and permissions
        var roles = await _context.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == user.Id)
            .Select(ur => ur.Role.Code)
            .ToListAsync();

        var permissions = await _permissionEvaluator.GetUserPermissionsAsync(user.Id);

        // 6. Generate access JWT token
        var (accessToken, expiresAtUtc) = _jwtTokenService.GenerateAccessToken(user, roles, permissions);

        await WriteLoginAuditAsync(user.TenantId, user.Email, "USER.LOGIN_SUCCESS", "SUCCESS", "Login successful", sourceIp, correlationId);

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAtUtc = expiresAtUtc,
            User = new UserInfo
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Roles = roles,
                Permissions = permissions,
                MustChangePassword = user.MustChangePassword
            }
        };
    }

    public async Task<bool> RegisterAsync(RegisterRequest request, string? correlationId)
    {
        var tenantId = _tenantContext.TenantId;

        // Check unique constraint
        var exists = await _context.Users.AnyAsync(u => u.Email == request.Email);
        if (exists) return false;

        var user = new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            HashAlgorithm = _passwordHasher.AlgorithmName,
            AccountStatus = "Active", // Seed default user as Active directly
            MustChangePassword = false,
            TenantId = tenantId
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync();

        // Assign default User role
        var defaultRole = await _context.Roles.FirstOrDefaultAsync(r => r.Code == "User");
        if (defaultRole != null)
        {
            await _context.UserRoles.AddAsync(new UserRole
            {
                UserId = user.Id,
                RoleId = defaultRole.Id,
                AssignedBy = "REGISTRATION"
            });
            await _context.SaveChangesAsync();
        }

        // Write Audit Event (Rule 09 / AU1)
        await _auditWriter.WriteAsync(new AuditEvent
        {
            TenantId = tenantId,
            EventType = "USER.REGISTERED",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            Action = "CREATE",
            AfterValue = $"{{\"email\":\"{user.Email}\"}}",
            PerformedBy = "SYSTEM",
            PerformedAtUtc = DateTime.UtcNow,
            Channel = "WEB",
            CorrelationId = correlationId,
            Outcome = "SUCCESS"
        });

        return true;
    }

    public async Task<LoginResponse?> RefreshTokenAsync(RefreshTokenRequest request, string? correlationId)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.RefreshToken == request.RefreshToken);

        if (user == null || user.RefreshTokenExpiresAtUtc < DateTime.UtcNow)
        {
            return null;
        }

        // Generate new tokens
        var roles = await _context.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == user.Id)
            .Select(ur => ur.Role.Code)
            .ToListAsync();

        var permissions = await _permissionEvaluator.GetUserPermissionsAsync(user.Id);

        var (accessToken, expiresAtUtc) = _jwtTokenService.GenerateAccessToken(user, roles, permissions);
        var newRefreshToken = _jwtTokenService.GenerateRefreshToken();
        var refreshTokenExpiryDaysVal = await _configResolver.GetAsync<int>("AUTH_REFRESH_TOKEN_EXPIRY_DAYS");
        var refreshTokenExpiryDays = refreshTokenExpiryDaysVal == 0 ? 7 : refreshTokenExpiryDaysVal;

        user.RefreshToken = newRefreshToken;
        user.RefreshTokenExpiresAtUtc = DateTime.UtcNow.AddDays(refreshTokenExpiryDays);
        await _context.SaveChangesAsync();

        return new LoginResponse
        {
            AccessToken = accessToken,
            RefreshToken = newRefreshToken,
            ExpiresAtUtc = expiresAtUtc,
            User = new UserInfo
            {
                Id = user.Id,
                Email = user.Email,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Roles = roles,
                Permissions = permissions,
                MustChangePassword = user.MustChangePassword
            }
        };
    }

    public async Task<bool> LogoutAsync(int userId, string? correlationId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return false;

        user.RefreshToken = null;
        user.RefreshTokenExpiresAtUtc = null;
        await _context.SaveChangesAsync();

        await _auditWriter.WriteAsync(new AuditEvent
        {
            TenantId = user.TenantId,
            EventType = "USER.LOGOUT",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            Action = "LOGOUT",
            PerformedBy = userId.ToString(),
            PerformedAtUtc = DateTime.UtcNow,
            Channel = "WEB",
            CorrelationId = correlationId,
            Outcome = "SUCCESS"
        });

        return true;
    }

    private async Task WriteLoginAuditAsync(Guid tenantId, string email, string eventType, string outcome, string details, string? sourceIp, string? correlationId)
    {
        await _auditWriter.WriteAsync(new AuditEvent
        {
            TenantId = tenantId,
            EventType = eventType,
            EntityType = "User",
            EntityId = "0",
            Action = "LOGIN",
            AfterValue = $"{{\"email\":\"{email}\",\"details\":\"{details}\"}}",
            PerformedBy = email,
            PerformedAtUtc = DateTime.UtcNow,
            Channel = "WEB",
            CorrelationId = correlationId,
            Outcome = outcome,
            SourceIp = sourceIp
        });
    }
}
// Note: Authentication lockouts and threshold parameters are read dynamically using IConfigResolver per Rule 17 / AL5.
