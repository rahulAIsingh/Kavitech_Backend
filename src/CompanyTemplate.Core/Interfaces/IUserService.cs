using CompanyTemplate.Core.DTOs;
using CompanyTemplate.Core.DTOs.Users;

namespace CompanyTemplate.Core.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetPagedAsync(PagedRequest request);
    
    Task<UserDto?> GetByIdAsync(int id);
    
    Task<UserDto?> CreateAsync(CreateUserRequest request, string? correlationId);
    
    Task<UserDto?> UpdateAsync(int id, UpdateUserRequest request, string? correlationId);
    
    Task<bool> DeleteAsync(int id, string? correlationId);
}
