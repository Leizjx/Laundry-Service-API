using LaundryServiceAPI.DTOs.Common;
using LaundryServiceAPI.Models;

namespace LaundryServiceAPI.Repositories
{
    public interface IUserRepository
    {
        Task<PagedResult<User>> GetAllAsync(UserQueryParameters queryParams);
        Task<User?> GetByIdAsync(int id);
        Task<bool> ExistsAsync(string? username, string? email, string? phone, int? excludedUserId = null);
        Task AddAsync(User user);
        void Update(User user);
        void Delete(User user);
        Task<bool> SaveChangesAsync();
    }
}
