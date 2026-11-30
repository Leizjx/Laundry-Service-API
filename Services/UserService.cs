using LaundryServiceAPI.DTOs;
using LaundryServiceAPI.DTOs.Common;
using LaundryServiceAPI.Models;
using LaundryServiceAPI.Repositories;
using Microsoft.AspNetCore.Identity;

namespace LaundryServiceAPI.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UserService(IUserRepository userRepository, IPasswordHasher<User> passwordHasher)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }

        public async Task<PagedResult<UserResponseDto>> GetAllAsync(UserQueryParameters queryParams)
        {
            var users = await _userRepository.GetAllAsync(queryParams);
            return new PagedResult<UserResponseDto>(
                users.Items.Select(MapToResponseDto).ToList(),
                users.TotalCount, users.PageNumber, users.PageSize);
        }

        public async Task<UserResponseDto?> GetByIdAsync(int id)
        {
            var user = await _userRepository.GetByIdAsync(id);
            return user == null ? null : MapToResponseDto(user);
        }

        public async Task<(bool IsSuccess, string Message, UserResponseDto? Data)> RegisterAsync(UserRegisterDto request)
        {
            var username = request.Username.ToLowerInvariant();
            if (await _userRepository.ExistsAsync(username, request.Email, request.Phone))
            {
                return (false, "Username, email hoặc số điện thoại đã được sử dụng.", null);
            }

            var user = new User
            {
                Username = username,
                CreatedAt = DateTime.UtcNow,
                FullName = request.FullName,
                Email = request.Email,
                Phone = request.Phone,
                Role = UserRoles.Customer
            };
            user.PasswordHash = Convert.FromBase64String(_passwordHasher.HashPassword(user, request.Password));

            await _userRepository.AddAsync(user);
            await _userRepository.SaveChangesAsync();

            return (true, "Đăng ký tài khoản thành công!", MapToResponseDto(user));
        }

        public async Task<(bool IsSuccess, string Message, bool NotFound)> UpdateAsync(int id, UserUpdateDto request)
        {
            var user = await _userRepository.GetByIdAsync(id);
            if (user == null)
            {
                return (false, "Không tìm thấy người dùng này!", true);
            }

            var username = string.IsNullOrEmpty(request.Username) ? null : request.Username.ToLowerInvariant();
            var email = string.IsNullOrEmpty(request.Email) ? null : request.Email;
            var phone = string.IsNullOrEmpty(request.Phone) ? null : request.Phone;
            if (await _userRepository.ExistsAsync(username, email, phone, id))
            {
                return (false, "Username, email hoặc số điện thoại đã được sử dụng.", false);
            }

            if (username != null) user.Username = username;
            if (!string.IsNullOrEmpty(request.FullName)) user.FullName = request.FullName;
            if (email != null) user.Email = email;
            if (phone != null) user.Phone = phone;
            if (!string.IsNullOrEmpty(request.Role)) user.Role = request.Role;
            if (!string.IsNullOrEmpty(request.Password))
            {
                user.PasswordHash = Convert.FromBase64String(_passwordHasher.HashPassword(user, request.Password));
            }

            _userRepository.Update(user);
            await _userRepository.SaveChangesAsync();

            return (true, "Cập nhật thông tin thành công!", false);
        }

        public async Task<(bool IsSuccess, string Message)> DeleteAsync(int id)
        {
            var user = await _userRepository.GetByIdAsync(id);
            if (user == null)
            {
                return (false, "Không tìm thấy người dùng này!");
            }

            _userRepository.Delete(user);
            await _userRepository.SaveChangesAsync();

            return (true, "Xóa người dùng thành công!");
        }

        private static UserResponseDto MapToResponseDto(User user) => new()
        {
            Id = user.Id,
            Username = user.Username,
            CreatedAt = user.CreatedAt,
            FullName = user.FullName,
            Email = user.Email,
            Phone = user.Phone,
            Role = user.Role
        };
    }
}
