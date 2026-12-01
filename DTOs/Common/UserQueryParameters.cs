using System.ComponentModel.DataAnnotations;

namespace LaundryServiceAPI.DTOs.Common
{
    public class UserQueryParameters
    {
        private const int MaxPageSize = 50;
        private int _pageSize = 10;

        [Range(1, int.MaxValue, ErrorMessage = "Số trang phải lớn hơn hoặc bằng 1.")]
        public int PageNumber { get; set; } = 1;

        [Range(1, MaxPageSize, ErrorMessage = "Số bản ghi mỗi trang phải từ 1 đến 50.")]
        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = Math.Min(value, MaxPageSize);
        }

        [StringLength(254, ErrorMessage = "Từ khóa tìm kiếm không được vượt quá 254 ký tự.")]
        public string? SearchTerm { get; set; }

        [StringLength(254, ErrorMessage = "Email không được vượt quá 254 ký tự.")]
        public string? Email { get; set; }

        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Số điện thoại phải gồm 10 chữ số.")]
        public string? Phone { get; set; }

        [RegularExpression(@"(?i)^(Customer|Admin)$", ErrorMessage = "Role phải là Customer hoặc Admin.")]
        public string? Role { get; set; }

        [RegularExpression(@"(?i)^(id|username|fullname|email|phone|createdat)$",
            ErrorMessage = "Chỉ được sắp xếp theo Id, Username, FullName, Email, Phone hoặc CreatedAt.")]
        public string? SortBy { get; set; } = "Username";

        public bool IsDescending { get; set; }
    }
}
