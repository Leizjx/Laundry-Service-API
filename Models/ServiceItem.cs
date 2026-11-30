using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LaundryServiceAPI.Validation;

namespace LaundryServiceAPI.Models
{
    public class ServiceItem
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Tên dịch vụ không được để trống.")]
        [StringLength(100, ErrorMessage = "Tên dịch vụ không được vượt quá 100 ký tự.")]
        public required string Name { get; set; } // VD: Giặt sấy, Giặt khô áo Vest

        [ServicePrice]
        [DecimalPlaces(2)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }        // Giá tiền

        [Required(ErrorMessage = "Vui lòng nhập đơn vị tính (kg, cái, combo...).")]
        [StringLength(50, ErrorMessage = "Đơn vị tính không được vượt quá 50 ký tự.")]
        public required string Unit { get; set; } // Đơn vị tính: "kg", "cái", "combo"
    }
}
