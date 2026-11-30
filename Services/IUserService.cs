using LaundryServiceAPI.DTOs;
using LaundryServiceAPI.DTOs.Common;

namespace LaundryServiceAPI.Services
{
    public interface IUserService
    {
        Task<PagedResult<UserResponseDto>> GetAllAsync(UserQueryParameters queryParams);
        Task<UserResponseDto?> GetByIdAsync(int id);
        Task<(bool IsSuccess, string Message, UserResponseDto? Data)> RegisterAsync(UserRegisterDto request);
        Task<(bool IsSuccess, string Message, bool NotFound)> UpdateAsync(int id, UserUpdateDto request);
        Task<(bool IsSuccess, string Message)> DeleteAsync(int id);
    }
}
