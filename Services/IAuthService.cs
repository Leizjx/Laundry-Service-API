using LaundryServiceAPI.DTOs;

namespace LaundryServiceAPI.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDto?> LoginAsync(UserLoginDto request);
    }
}
