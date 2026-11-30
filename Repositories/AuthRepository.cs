using LaundryServiceAPI.Data;
using LaundryServiceAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace LaundryServiceAPI.Repositories
{
    public class AuthRepository : IAuthRepository
    {
        private readonly AppDbContext _context;

        public AuthRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByUsernameAsync(string username)
        {
            var normalizedUsername = username.ToLowerInvariant();
            return await _context.Users.FirstOrDefaultAsync(user =>
                user.Username.ToLower() == normalizedUsername);
        }

        public void Update(User user)
        {
            _context.Users.Update(user);
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
