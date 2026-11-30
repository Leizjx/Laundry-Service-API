using System.ComponentModel.DataAnnotations;

namespace LaundryServiceAPI.DTOs
{
    public class UserRegisterDto : UserDto
    {
        [Required(ErrorMessage = "Tên đăng nhập không được để trống.")]
        [RegularExpression(@"^[a-zA-Z][a-zA-Z0-9_.-]{2,49}$",
            ErrorMessage = "Username phải từ 3 đến 50 ký tự, bắt đầu bằng chữ cái và chỉ chứa chữ, số, _, . hoặc -.")]
        public required string Username { get; set; }
    }
}
