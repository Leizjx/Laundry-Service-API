using System.ComponentModel.DataAnnotations;
using LaundryServiceAPI.Validation;

namespace LaundryServiceAPI.DTOs
{
    public class UserUpdateDto
    {
        [RegularExpression(@"^[a-zA-Z][a-zA-Z0-9_.-]{2,49}$",
            ErrorMessage = "Username phải từ 3 đến 50 ký tự, bắt đầu bằng chữ cái và chỉ chứa chữ, số, _, . hoặc -.")]
        public string? Username { get; set; }

        [FullName]
        public string? FullName { get; set; }

        [UserEmail]
        public string? Email { get; set; }

        [StringLength(10)]
        [VietnamesePhone]
        public string? Phone { get; set; }

        [RegularExpression(@"\A[\s\S]{6,128}\z", ErrorMessage = "Mật khẩu phải từ 6 đến 128 ký tự.")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        [RegularExpression("^(Customer|Admin)$", ErrorMessage = "Role phải là Customer hoặc Admin.")]
        public string? Role { get; set; }
    }
}
