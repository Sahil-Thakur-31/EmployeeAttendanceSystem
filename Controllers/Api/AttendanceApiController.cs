using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EmployeeAttendanceSystem.DTOs;
using EmployeeAttendanceSystem.Services;

namespace EmployeeAttendanceSystem.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public class AttendanceApiController : ControllerBase
    {
        private readonly IAttendanceService _attendanceService;

        public AttendanceApiController(IAttendanceService attendanceService)
        {
            _attendanceService = attendanceService;
        }

        [HttpPost("checkin")]
        public async Task<IActionResult> CheckIn([FromBody] CheckInRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int employeeId))
            {
                return Unauthorized(new { Error = "User context missing from token." });
            }

            var (attendance, errorMessage) = await _attendanceService.CheckInAsync(employeeId, request.Latitude, request.Longitude, request.WorkType);

            if (attendance == null)
            {
                return BadRequest(new { Error = errorMessage });
            }

            return Ok(new
            {
                Message = "Check-in successful.",
                CheckInTime = attendance.CheckInTime,
                Status = attendance.Status,
                WorkType = attendance.WorkType
            });
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> CheckOut([FromBody] CheckOutRequest request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int employeeId))
            {
                return Unauthorized(new { Error = "User context missing from token." });
            }

            var (attendance, errorMessage) = await _attendanceService.CheckOutAsync(employeeId, request.Latitude, request.Longitude);

            if (attendance == null)
            {
                return BadRequest(new { Error = errorMessage });
            }

            return Ok(new
            {
                Message = "Check-out successful.",
                CheckOutTime = attendance.CheckOutTime,
                WorkHours = attendance.WorkHours
            });
        }

        [HttpGet("status")]
        public async Task<IActionResult> GetStatus()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int employeeId))
            {
                return Unauthorized(new { Error = "User context missing from token." });
            }

            var attendance = await _attendanceService.GetTodayAttendanceAsync(employeeId);
            
            if (attendance == null)
            {
                return Ok(new { CheckedIn = false });
            }

            return Ok(new
            {
                CheckedIn = true,
                CheckInTime = attendance.CheckInTime,
                CheckedOut = attendance.CheckOutTime != null,
                CheckOutTime = attendance.CheckOutTime,
                WorkHours = attendance.WorkHours,
                WorkType = attendance.WorkType,
                Status = attendance.Status
            });
        }
    }
}
