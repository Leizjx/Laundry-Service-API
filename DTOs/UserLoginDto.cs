using System.ComponentModel.DataAnnotations;

namespace LaundryServiceAPI.DTOs
{
    public class UserLoginDto
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập.")]
        [StringLength(50)]
        public required string Username { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        [StringLength(128)]
        [DataType(DataType.Password)]
        public required string Password { get; set; }
    }
}
