using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using EmployeeAttendanceSystem.DTOs;
using EmployeeAttendanceSystem.Services;

namespace EmployeeAttendanceSystem.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthApiController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthApiController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var (employee, errorMessage) = await _authService.AuthenticateAsync(request.Email, request.Password);

            if (employee == null)
            {
                return Unauthorized(new { Error = errorMessage });
            }

            var token = _authService.GenerateJwtToken(employee);

            return Ok(new LoginResponse
            {
                Token = token,
                Email = employee.Email,
                Role = employee.Role,
                FullName = employee.FullName
            });
        }
    }
}
