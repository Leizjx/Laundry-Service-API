using LaundryServiceAPI.Data;
using LaundryServiceAPI.DTOs;
using LaundryServiceAPI.Models;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using Microsoft.AspNetCore.Authorization;

namespace LaundryServiceAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = UserRoles.Admin)]
    public class ServicesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ServicesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Lấy danh sách bảng giá dịch vụ
        [HttpGet]
        [AllowAnonymous]
        public IActionResult GetServices()
        {
            return Ok(_context.ServiceItems.ToList());
        }

        // POST: Thêm dịch vụ mới vào tiệm
        [HttpPost]
        public IActionResult CreateService([FromBody] ServiceItemDto dto)
        {
            var service = new ServiceItem
            {
                Name = dto.Name,
                Price = dto.Price,
                Unit = dto.Unit
            };

            _context.ServiceItems.Add(service);
            _context.SaveChanges();

            return Ok(new { message = "Thêm dịch vụ thành công!", serviceId = service.Id });
        }
        [HttpPut("{id}")]
        public IActionResult UpdateService(int id, [FromBody] ServiceItemDto dto)
        {
            var service = _context.ServiceItems.Find(id);
            if (service == null)
            {
                return NotFound(new { message = "Không tìm thấy dịch vụ này!" });
            }

            service.Name = dto.Name;
            service.Price = dto.Price;
            service.Unit = dto.Unit;

            _context.SaveChanges();
            return Ok(new { message = "Cập nhật dịch vụ thành công!" });
        }

        // DELETE: Xóa một dịch vụ
        [HttpDelete("{id}")]
        public IActionResult DeleteService(int id)
        {
            var service = _context.ServiceItems.Find(id);
            if (service == null)
            {
                return NotFound(new { message = "Không tìm thấy dịch vụ này!" });
            }

            _context.ServiceItems.Remove(service);
            _context.SaveChanges();
            return Ok(new { message = "Xóa dịch vụ thành công!" });
        }
    }
}
