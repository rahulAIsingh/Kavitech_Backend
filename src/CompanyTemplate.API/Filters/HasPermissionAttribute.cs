using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using CompanyTemplate.Core.Interfaces;
using CompanyTemplate.Core.DTOs;

namespace CompanyTemplate.API.Filters;

/// <summary>
/// Authorizes access to an endpoint based on granular permission key.
/// Replaces inline role checks (Rule 03).
/// Usage: [HasPermission("users.profile.view")]
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class HasPermissionAttribute : TypeFilterAttribute
{
    public HasPermissionAttribute(string permission) : base(typeof(PermissionAuthorizationFilter))
    {
        Arguments = new object[] { permission };
    }
}

public class PermissionAuthorizationFilter : IAsyncAuthorizationFilter
{
    private readonly string _permission;

    public PermissionAuthorizationFilter(string permission)
    {
        _permission = permission;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var httpContext = context.HttpContext;
        var currentUser = httpContext.RequestServices.GetRequiredService<ICurrentUserAccessor>();
        var permissionEvaluator = httpContext.RequestServices.GetRequiredService<IPermissionEvaluator>();

        // 1. Ensure user is authenticated
        if (!currentUser.IsAuthenticated || !currentUser.UserId.HasValue)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // 2. Evaluate permissions (Rule 03)
        var hasPermission = await permissionEvaluator.HasPermissionAsync(currentUser.UserId.Value, _permission);
        if (!hasPermission)
        {
            var correlationId = httpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
            
            // Format standard Forbidden ApiError response shape (Rule 06 / Rule 99)
            context.Result = new ObjectResult(ApiError.Forbidden(correlationId))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}
