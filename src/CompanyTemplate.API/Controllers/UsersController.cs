using Asp.Versioning;
using CompanyTemplate.API.Filters;
using CompanyTemplate.Core.DTOs;
using CompanyTemplate.Core.DTOs.Users;
using CompanyTemplate.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CompanyTemplate.API.Controllers;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
[ApiVersion("1.0")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    [HasPermission("users.view")]
    public async Task<IActionResult> GetPaged([FromQuery] PagedRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        
        var result = await _userService.GetPagedAsync(request);
        
        return Ok(ApiResponse<PagedResult<UserDto>>.Ok(result, correlationId));
    }

    [HttpGet("{id:int}")]
    [HasPermission("users.view")]
    public async Task<IActionResult> GetById(int id)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        var result = await _userService.GetByIdAsync(id);
        if (result == null)
        {
            return NotFound(ApiError.NotFound($"User with ID {id} not found.", correlationId));
        }

        return Ok(ApiResponse<UserDto>.Ok(result, correlationId));
    }

    [HttpPost]
    [HasPermission("users.create")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiError.Validation("Validation failed", "", correlationId));
        }

        var result = await _userService.CreateAsync(request, correlationId);
        if (result == null)
        {
            return Conflict(ApiError.Conflict("A user with this email address already exists.", correlationId));
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Id }, ApiResponse<UserDto>.Ok(result, correlationId));
    }

    [HttpPut("{id:int}")]
    [HasPermission("users.edit")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserRequest request)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        if (!ModelState.IsValid)
        {
            return BadRequest(ApiError.Validation("Validation failed", "", correlationId));
        }

        var result = await _userService.UpdateAsync(id, request, correlationId);
        if (result == null)
        {
            return NotFound(ApiError.NotFound($"User with ID {id} not found.", correlationId));
        }

        return Ok(ApiResponse<UserDto>.Ok(result, correlationId));
    }

    [HttpDelete("{id:int}")]
    [HasPermission("users.delete")]
    public async Task<IActionResult> Delete(int id)
    {
        var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        var success = await _userService.DeleteAsync(id, correlationId);
        if (!success)
        {
            return NotFound(ApiError.NotFound($"User with ID {id} not found.", correlationId));
        }

        return Ok(ApiResponse<string>.Ok("User deleted successfully.", correlationId));
    }
}
// Note: Roles and access control checked using custom HasPermission filters per Rule 03 & Rule 06.
