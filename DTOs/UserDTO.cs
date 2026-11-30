using System.ComponentModel.DataAnnotations;
using LaundryServiceAPI.Validation;

namespace LaundryServiceAPI.DTOs
{
    public class UserDto
    {
        [Required(ErrorMessage = "Họ và tên không được để trống.")]
        [FullName]
        public required string FullName { get; set; }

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
