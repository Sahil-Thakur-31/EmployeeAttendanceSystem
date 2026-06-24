using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EmployeeAttendanceSystem.Services;

namespace EmployeeAttendanceSystem.Controllers
{
    [Authorize]
    public class AttendanceController : Controller
    {
        private readonly IAttendanceService _attendanceService;

        public AttendanceController(IAttendanceService attendanceService)
        {
            _attendanceService = attendanceService;
        }

        // GET: Attendance
        public async Task<IActionResult> Index(DateTime? filterDate)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdStr, out int userId);

            if (role == "Admin" || role == "HR")
            {
                ViewBag.FilterDate = filterDate?.ToString("yyyy-MM-dd");
                ViewBag.MyHistory = await _attendanceService.GetEmployeeHistoryAsync(userId);
                ViewBag.TodayAttendance = await _attendanceService.GetTodayAttendanceAsync(userId);
                var history = await _attendanceService.GetAllHistoryAsync(filterDate);
                return View("AdminIndex", history);
            }
            else
            {
                var history = await _attendanceService.GetEmployeeHistoryAsync(userId);
                ViewBag.TodayAttendance = await _attendanceService.GetTodayAttendanceAsync(userId);
                return View("EmployeeIndex", history);
            }
        }

        // POST: Attendance/CheckIn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckIn(double latitude, double longitude, string workType)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (attendance, errorMessage) = await _attendanceService.CheckInAsync(userId, latitude, longitude, workType);

            if (attendance == null)
            {
                TempData["ErrorMessage"] = errorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Successfully checked in!";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Attendance/CheckOut
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckOut(double latitude, double longitude)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (attendance, errorMessage) = await _attendanceService.CheckOutAsync(userId, latitude, longitude);

            if (attendance == null)
            {
                TempData["ErrorMessage"] = errorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = $"Successfully checked out! Worked {attendance.WorkHours:F2} hours.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
