using LaundryServiceAPI.Data;
using LaundryServiceAPI.DTOs;
using LaundryServiceAPI.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.ComponentModel.DataAnnotations;

namespace LaundryServiceAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Xem tất cả đơn hàng
        [HttpGet]
        public IActionResult GetOrders()
        {
            return Ok(_context.Orders.ToList());
        }

        // POST: Khách hàng đặt đơn mới
        [HttpPost]
        public IActionResult CreateOrder([FromBody] OrderDto dto)
        {
            // Kiểm tra xem User ID này có tồn tại trong Database không
            var user = _context.Users.Find(dto.UserId);
            if (user == null)
            {
                return NotFound(new { message = "Không tìm thấy khách hàng này! Vui lòng đăng ký trước." });
            }

            // Tạo đơn hàng mới
            var order = new Order
            {
                UserId = dto.UserId,
                PickupAddress = dto.PickupAddress,
                TotalAmount = dto.TotalAmount,
                Status = "Chờ lấy hàng" // Mặc định khi mới đặt
            };

            _context.Orders.Add(order);
            _context.SaveChanges();

            return Ok(new { message = "Đặt đơn giặt thành công!", orderId = order.Id });
        }
        // PUT: Cập nhật đơn hàng (thường dùng để đổi Status)
        [HttpPut("{id}")]
        public IActionResult UpdateOrder(int id, [FromBody] OrderDto dto,
            [FromQuery, StringLength(50, ErrorMessage = "Trạng thái đơn hàng không được vượt quá 50 ký tự.")] string newStatus)
        {
            var order = _context.Orders.Find(id);
            if (order == null)
            {
                return NotFound(new { message = "Không tìm thấy đơn hàng này!" });
            }

            // Cập nhật các thông tin cơ bản
            order.PickupAddress = dto.PickupAddress;
            order.TotalAmount = dto.TotalAmount;

            // Nếu có truyền trạng thái mới lên thì cập nhật
            if (!string.IsNullOrEmpty(newStatus))
            {
                order.Status = newStatus;
            }

            _context.SaveChanges();
            return Ok(new { message = "Cập nhật đơn hàng thành công!", currentStatus = order.Status });
        }

        // DELETE: Hủy/Xóa đơn hàng
        [HttpDelete("{id}")]
        public IActionResult DeleteOrder(int id)
        {
            var order = _context.Orders.Find(id);
            if (order == null)
            {
                return NotFound(new { message = "Không tìm thấy đơn hàng này!" });
            }

            _context.Orders.Remove(order);
            _context.SaveChanges();
            return Ok(new { message = "Hủy đơn hàng thành công!" });
        }
    }
}
