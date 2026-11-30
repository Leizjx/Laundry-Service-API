using System.ComponentModel.DataAnnotations;
using LaundryServiceAPI.Validation;

namespace LaundryServiceAPI.DTOs
{
    public class OrderDto
    {
        [PositiveId(ErrorMessage = "ID khách hàng phải lớn hơn 0.")]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Địa chỉ lấy đồ không được để trống.")]
        [StringLength(500, ErrorMessage = "Địa chỉ lấy đồ không được vượt quá 500 ký tự.")]
        public required string PickupAddress { get; set; }

        [NonNegativeAmount]
        [DecimalPlaces(2)]
        public decimal TotalAmount { get; set; } // Tổng tiền đơn hàng
    }
}
