using System.ComponentModel.DataAnnotations;
using LaundryServiceAPI.Validation;

namespace LaundryServiceAPI.DTOs
{
    public class ServiceItemDto
    {
        [Required(ErrorMessage = "Tên dịch vụ không được để trống.")]
        [StringLength(100, ErrorMessage = "Tên dịch vụ không được vượt quá 100 ký tự.")]
        public required string Name { get; set; }

        [ServicePrice]
        [DecimalPlaces(2)]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập đơn vị tính (kg, cái, combo...).")]
        [StringLength(50, ErrorMessage = "Đơn vị tính không được vượt quá 50 ký tự.")]
        public required string Unit { get; set; }
    }
}
