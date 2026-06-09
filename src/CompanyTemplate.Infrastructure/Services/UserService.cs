using System.Text.Json;
using CompanyTemplate.Core.DTOs;
using CompanyTemplate.Core.DTOs.Users;
using CompanyTemplate.Core.Entities.Auth;
using CompanyTemplate.Core.Interfaces;
using CompanyTemplate.Core.Models;
using CompanyTemplate.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CompanyTemplate.Infrastructure.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditWriter _auditWriter;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly ITenantContext _tenantContext;

    public UserService(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        IAuditWriter auditWriter,
        ICurrentUserAccessor currentUser,
        ITenantContext tenantContext)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _auditWriter = auditWriter;
        _currentUser = currentUser;
        _tenantContext = tenantContext;
    }

    public async Task<PagedResult<UserDto>> GetPagedAsync(PagedRequest request)
    {
        var query = _context.Users
            .AsNoTracking();

        // 1. Apply search filter
        if (!string.IsNullOrEmpty(request.Search))
        {
            // Do NOT use ToLower() inside LINQ queries per Rule 99 / Data Anti-Patterns
            query = query.Where(u => u.FirstName.Contains(request.Search) || 
                                     u.LastName.Contains(request.Search) || 
                                     u.Email.Contains(request.Search));
        }

        // 2. Count total records before pagination
        var totalCount = await query.CountAsync();

        // 3. Apply sorting (simplified sorting logic for boilerplate)
        if (!string.IsNullOrEmpty(request.SortBy))
        {
            var isDesc = request.SortDirection?.Equals("desc", StringComparison.OrdinalIgnoreCase) ?? false;
            query = request.SortBy.ToLower() switch
            {
                "email" => isDesc ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
                "firstname" => isDesc ? query.OrderByDescending(u => u.FirstName) : query.OrderBy(u => u.FirstName),
                "lastname" => isDesc ? query.OrderByDescending(u => u.LastName) : query.OrderBy(u => u.LastName),
                _ => isDesc ? query.OrderByDescending(u => u.Id) : query.OrderBy(u => u.Id)
            };
        }
        else
        {
            query = query.OrderBy(u => u.Id);
        }

        // 4. Apply pagination with hard max cap of 500 records per Rule 06 / A3
        var pageSize = Math.Min(request.PageSize, 500);
        var skip = (request.Page - 1) * pageSize;

        var users = await query
            .Skip(skip)
            .Take(pageSize)
            .Select(u => new UserDto
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                IsActive = u.IsActive,
                AccountStatus = u.AccountStatus,
                LastLoginAtUtc = u.LastLoginAtUtc,
                Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
            })
            .ToListAsync();

        return new PagedResult<UserDto>(users, totalCount, request.Page, pageSize);
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserDto
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                IsActive = u.IsActive,
                AccountStatus = u.AccountStatus,
                LastLoginAtUtc = u.LastLoginAtUtc,
                Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
            })
            .FirstOrDefaultAsync();
    }

    public async Task<UserDto?> CreateAsync(CreateUserRequest request, string? correlationId)
    {
        // Check uniqueness
        var emailExists = await _context.Users.AnyAsync(u => u.Email == request.Email);
        if (emailExists) return null;

        var user = new User
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            HashAlgorithm = _passwordHasher.AlgorithmName,
            IsActive = true,
            AccountStatus = "Active",
            MustChangePassword = false,
            TenantId = _tenantContext.TenantId
        };

        await _context.Users.AddAsync(user);
        await _context.SaveChangesAsync(); // auto-fills audit fields

        // Assign Roles
        if (request.Roles.Any())
        {
            var roles = await _context.Roles
                .Where(r => request.Roles.Contains(r.Code))
                .ToListAsync();

            foreach (var role in roles)
            {
                await _context.UserRoles.AddAsync(new UserRole
                {
                    UserId = user.Id,
                    RoleId = role.Id,
                    AssignedBy = _currentUser.UserId?.ToString() ?? "SYSTEM"
                });
            }
            await _context.SaveChangesAsync();
        }

        var resultDto = await GetByIdAsync(user.Id);

        // Write Audit Log for CREATE (Rule 09 / AU1)
        await _auditWriter.WriteAsync(new AuditEvent
        {
            TenantId = user.TenantId,
            EventType = "USER.CREATED",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            Action = "CREATE",
            AfterValue = JsonSerializer.Serialize(resultDto),
            PerformedBy = _currentUser.UserId?.ToString() ?? "SYSTEM",
            PerformedAtUtc = DateTime.UtcNow,
            Channel = "WEB",
            CorrelationId = correlationId,
            Outcome = "SUCCESS"
        });

        return resultDto;
    }

    public async Task<UserDto?> UpdateAsync(int id, UpdateUserRequest request, string? correlationId)
    {
        var user = await _context.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null) return null;

        // Capture State BEFORE update for audit logs (Rule 09 / AU2)
        var beforeState = new UserDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email,
            IsActive = user.IsActive,
            AccountStatus = user.AccountStatus,
            LastLoginAtUtc = user.LastLoginAtUtc,
            Roles = await _context.UserRoles.Where(ur => ur.UserId == user.Id).Select(ur => ur.Role.Code).ToListAsync()
        };

        // Update fields
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.IsActive = request.IsActive;
        user.AccountStatus = request.IsActive ? "Active" : "Disabled";

        // Update Roles (reconcile list)
        _context.UserRoles.RemoveRange(user.UserRoles);
        
        if (request.Roles.Any())
        {
            var roles = await _context.Roles
                .Where(r => request.Roles.Contains(r.Code))
                .ToListAsync();

            foreach (var role in roles)
            {
                user.UserRoles.Add(new UserRole
                {
                    UserId = user.Id,
                    RoleId = role.Id,
                    AssignedBy = _currentUser.UserId?.ToString() ?? "SYSTEM"
                });
            }
        }

        await _context.SaveChangesAsync();

        var resultDto = await GetByIdAsync(user.Id);

        // Write Audit Log for UPDATE with Before and After states (Rule 09 / AU2)
        await _auditWriter.WriteAsync(new AuditEvent
        {
            TenantId = user.TenantId,
            EventType = "USER.UPDATED",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            Action = "UPDATE",
            BeforeValue = JsonSerializer.Serialize(beforeState),
            AfterValue = JsonSerializer.Serialize(resultDto),
            PerformedBy = _currentUser.UserId?.ToString() ?? "SYSTEM",
            PerformedAtUtc = DateTime.UtcNow,
            Channel = "WEB",
            CorrelationId = correlationId,
            Outcome = "SUCCESS"
        });

        return resultDto;
    }

    public async Task<bool> DeleteAsync(int id, string? correlationId)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null) return false;

        // Soft Delete (Rule 05 / GDPR three-state deletion checklist)
        // DbContext save handler automatically intercepts context.Remove(user)
        // and converts it to a soft-delete status write.
        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        // Write Audit Log for DELETE (Rule 09 / AU3)
        await _auditWriter.WriteAsync(new AuditEvent
        {
            TenantId = user.TenantId,
            EventType = "USER.DELETED",
            EntityType = "User",
            EntityId = user.Id.ToString(),
            Action = "DELETE",
            PerformedBy = _currentUser.UserId?.ToString() ?? "SYSTEM",
            PerformedAtUtc = DateTime.UtcNow,
            Channel = "WEB",
            CorrelationId = correlationId,
            Outcome = "SUCCESS"
        });

        return true;
    }
}
