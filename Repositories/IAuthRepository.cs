using LaundryServiceAPI.Models;

namespace LaundryServiceAPI.Repositories
{
    public interface IAuthRepository
    {
        Task<User?> GetByUsernameAsync(string username);
        void Update(User user);
        Task<bool> SaveChangesAsync();
    }
}
