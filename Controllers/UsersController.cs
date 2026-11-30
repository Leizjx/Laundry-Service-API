using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LaundryServiceAPI.DTOs;
using LaundryServiceAPI.DTOs.Common;
using LaundryServiceAPI.Models;
using LaundryServiceAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaundryServiceAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly IAuthService _authService;

        public UsersController(IUserService userService, IAuthService authService)
        {
            _userService = userService;
            _authService = authService;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login([FromBody] UserLoginDto dto)
        {
            var result = await _authService.LoginAsync(dto);
            return result == null
                ? Unauthorized(new { message = "Tên đăng nhập hoặc mật khẩu không chính xác." })
                : Ok(result);
        }

        [HttpGet]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<ActionResult<PagedResult<UserResponseDto>>> GetAll(
            [FromQuery] UserQueryParameters queryParams)
        {
            var users = await _userService.GetAllAsync(queryParams);
            return Ok(users);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<UserResponseDto>> GetById(int id)
        {
            if (!CanAccessUser(id))
            {
                return Forbid();
            }

            var user = await _userService.GetByIdAsync(id);
            if (user == null)
            {
                return NotFound(new { message = $"Không tìm thấy người dùng có Id = {id}" });
            }

            return Ok(user);
        }

        [HttpPost("register")]
        [AllowAnonymous]
        [ProducesResponseType<UserResponseDto>(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<UserResponseDto>> Register([FromBody] UserRegisterDto request)
        {
            var result = await _userService.RegisterAsync(request);
            if (!result.IsSuccess)
            {
                return BadRequest(new { message = result.Message });
            }

            return CreatedAtAction(nameof(GetById), new { id = result.Data!.Id }, result.Data);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UserUpdateDto request)
        {
            if (!CanAccessUser(id))
            {
                return Forbid();
            }

            if (!string.IsNullOrEmpty(request.Role) && !User.IsInRole(UserRoles.Admin))
            {
                return Forbid();
            }

            var result = await _userService.UpdateAsync(id, request);
            if (!result.IsSuccess)
            {
                return result.NotFound
                    ? NotFound(new { message = result.Message })
                    : BadRequest(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = UserRoles.Admin)]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _userService.DeleteAsync(id);
            if (!result.IsSuccess)
            {
                return NotFound(new { message = result.Message });
            }

            return Ok(new { message = result.Message });
        }

        private bool CanAccessUser(int id) => User.IsInRole(UserRoles.Admin)
            || int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var currentUserId)
                && currentUserId == id;
    }
}
