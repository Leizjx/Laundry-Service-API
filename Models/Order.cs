using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LaundryServiceAPI.Validation;

namespace LaundryServiceAPI.Models
{
    public class Order
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        // Khóa ngoại liên kết với bảng User (Ai là người đặt đơn này)
        [PositiveId(ErrorMessage = "ID khách hàng phải lớn hơn 0.")]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now; // Ngày đặt
        [Required(ErrorMessage = "Địa chỉ lấy đồ không được để trống.")]
        [StringLength(500, ErrorMessage = "Địa chỉ lấy đồ không được vượt quá 500 ký tự.")]
        public required string PickupAddress { get; set; }

        [Required(ErrorMessage = "Trạng thái đơn hàng không được để trống.")]
        [StringLength(50, ErrorMessage = "Trạng thái đơn hàng không được vượt quá 50 ký tự.")]
        public required string Status { get; set; } = "Chờ lấy hàng";

        [NonNegativeAmount]
        [DecimalPlaces(2)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }
    }
}
