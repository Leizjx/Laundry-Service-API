using System.Text.Json.Serialization;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LaundryServiceAPI.Validation;

namespace LaundryServiceAPI.Models
{
    public class User
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [StringLength(50, MinimumLength = 3)]
        [RegularExpression(@"^[a-zA-Z][a-zA-Z0-9_.-]{2,49}$")]
        public string Username { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required(ErrorMessage = "Họ và tên không được để trống.")]
        [FullName]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email không được để trống.")]
        [StringLength(254, ErrorMessage = "Email không được vượt quá 254 ký tự.")]
        [UserEmail]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Số điện thoại không được để trống.")]
        [StringLength(10, ErrorMessage = "Số điện thoại phải gồm 10 chữ số.")]
        [VietnamesePhone]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        [RegularExpression("^(Customer|Admin)$")]
        public string Role { get; set; } = UserRoles.Customer;

        // Chỉ lưu mã băm; không áp dụng quy tắc độ dài mật khẩu gốc ở đây.
        [JsonIgnore]
        [Required(ErrorMessage = "Mã băm mật khẩu không được để trống.")]
        [MinLength(1)]
        [MaxLength(512, ErrorMessage = "Mã băm mật khẩu không được vượt quá 512 byte.")]
        public byte[] PasswordHash { get; set; } = [];
    }
}
