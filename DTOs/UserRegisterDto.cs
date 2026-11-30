using System.ComponentModel.DataAnnotations;
using LaundryServiceAPI.Validation;

namespace LaundryServiceAPI.DTOs
{
    public class UserRegisterDto
    {
        [Required(ErrorMessage = "Tên đăng nhập không được để trống.")]
        [RegularExpression(@"^[a-zA-Z][a-zA-Z0-9_.-]{2,49}$",
            ErrorMessage = "Username phải từ 3 đến 50 ký tự, bắt đầu bằng chữ cái và chỉ chứa chữ, số, _, . hoặc -.")]
        public required string Username { get; set; }

        [Required(ErrorMessage = "Số điện thoại không được để trống.")]
        [StringLength(10, ErrorMessage = "Số điện thoại phải gồm 10 chữ số.")]
        [VietnamesePhone]
        public required string Phone { get; set; }

        [Required(ErrorMessage = "Email không được để trống.")]
        [StringLength(254, ErrorMessage = "Email không được vượt quá 254 ký tự.")]
        [UserEmail]
        public required string Email { get; set; }

        [Required(ErrorMessage = "Mật khẩu không được để trống.")]
        [UserPassword]
        [DataType(DataType.Password)]
        public required string Password { get; set; }
    }
}
