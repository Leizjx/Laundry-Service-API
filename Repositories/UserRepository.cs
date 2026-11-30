using System.ComponentModel.DataAnnotations;
using LaundryServiceAPI.Data;
using LaundryServiceAPI.DTOs.Common;
using LaundryServiceAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace LaundryServiceAPI.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<User>> GetAllAsync(UserQueryParameters queryParams)
        {
            ArgumentNullException.ThrowIfNull(queryParams);
            Validator.ValidateObject(
                queryParams, new ValidationContext(queryParams),
                validateAllProperties: true);

            var query = _context.Users.AsNoTracking();

            // Tìm kiếm gần đúng trên các thông tin hiện có của người dùng.
            if (!string.IsNullOrWhiteSpace(queryParams.SearchTerm))
            {
                var term = queryParams.SearchTerm.Trim().ToLower();
                query = query.Where(user => user.Username.ToLower().Contains(term)
                    || user.FullName.ToLower().Contains(term)
                    || user.Email.ToLower().Contains(term)
                    || user.Phone.Contains(term));
            }

            // Các bộ lọc chính xác được kết hợp với điều kiện tìm kiếm.
            if (!string.IsNullOrWhiteSpace(queryParams.Email))
            {
                var email = queryParams.Email.Trim();
                query = query.Where(user => user.Email == email);
            }

            if (!string.IsNullOrWhiteSpace(queryParams.Phone))
            {
                var phone = queryParams.Phone.Trim();
                query = query.Where(user => user.Phone == phone);
            }

            if (!string.IsNullOrWhiteSpace(queryParams.Role))
            {
                var role = queryParams.Role.ToLowerInvariant();
                query = query.Where(user => user.Role.ToLower() == role);
            }

            var sortedQuery = queryParams.SortBy?.ToLowerInvariant() switch
            {
                "id" => queryParams.IsDescending
                    ? query.OrderByDescending(user => user.Id)
                    : query.OrderBy(user => user.Id),
                "email" => queryParams.IsDescending
                    ? query.OrderByDescending(user => user.Email)
                    : query.OrderBy(user => user.Email),
                "phone" => queryParams.IsDescending
                    ? query.OrderByDescending(user => user.Phone)
                    : query.OrderBy(user => user.Phone),
                "fullname" => queryParams.IsDescending
                    ? query.OrderByDescending(user => user.FullName)
                    : query.OrderBy(user => user.FullName),
                "createdat" => queryParams.IsDescending
                    ? query.OrderByDescending(user => user.CreatedAt)
                    : query.OrderBy(user => user.CreatedAt),
                _ => queryParams.IsDescending
                    ? query.OrderByDescending(user => user.Username)
                    : query.OrderBy(user => user.Username)
            };

            var totalCount = await query.CountAsync();
            var offset = ((long)queryParams.PageNumber - 1) * queryParams.PageSize;

            // Trang vượt quá dữ liệu trả danh sách rỗng; tránh tràn số khi tính Skip.
            if (offset >= totalCount)
            {
                return new PagedResult<User>(Array.Empty<User>(), totalCount,
                    queryParams.PageNumber, queryParams.PageSize);
            }

            // Id giúp thứ tự phân trang ổn định khi nhiều người có cùng giá trị sắp xếp.
            var items = await sortedQuery.ThenBy(user => user.Id)
                .Skip((int)offset)
                .Take(queryParams.PageSize)
                .ToListAsync();

            return new PagedResult<User>(items, totalCount,
                queryParams.PageNumber, queryParams.PageSize);
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            return await _context.Users.FindAsync(id);
        }

        public async Task<bool> ExistsAsync(string? username, string? email, string? phone, int? excludedUserId = null)
        {
            var normalizedUsername = username?.ToLowerInvariant();
            var normalizedEmail = email?.ToLowerInvariant();
            return await _context.Users.AnyAsync(user =>
                (!excludedUserId.HasValue || user.Id != excludedUserId.Value)
                && ((normalizedUsername != null && user.Username.ToLower() == normalizedUsername)
                    || (normalizedEmail != null && user.Email.ToLower() == normalizedEmail)
                    || (phone != null && user.Phone == phone)));
        }

        public async Task AddAsync(User user)
        {
            await _context.Users.AddAsync(user);
        }

        public void Update(User user)
        {
            _context.Users.Update(user);
        }

        public void Delete(User user)
        {
            _context.Users.Remove(user);
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync() > 0;
        }
    }
}
