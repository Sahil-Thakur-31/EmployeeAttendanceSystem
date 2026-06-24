using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EmployeeAttendanceSystem.Data;
using EmployeeAttendanceSystem.Services;

namespace EmployeeAttendanceSystem.Controllers
{
    [Authorize]
    public class LeaveController : Controller
    {
        private readonly ILeaveService _leaveService;
        private readonly AppDbContext _context; // useful for quick context lookups

        public LeaveController(ILeaveService leaveService, AppDbContext context)
        {
            _leaveService = leaveService;
            _context = context;
        }

        // GET: Leave
        public async Task<IActionResult> Index()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdStr, out int userId);

            if (role == "Admin" || role == "HR")
            {
                var employee = await _context.Employees.FindAsync(userId);
                ViewBag.SickBalance = employee?.LeaveBalanceSick ?? 0;
                ViewBag.CasualBalance = employee?.LeaveBalanceCasual ?? 0;
                ViewBag.AnnualBalance = employee?.LeaveBalanceAnnual ?? 0;

                ViewBag.MyLeaves = await _leaveService.GetEmployeeLeavesAsync(userId);

                var allLeaves = await _leaveService.GetAllLeavesAsync();
                return View("AdminIndex", allLeaves);
            }
            else
            {
                var employee = await _context.Employees.FindAsync(userId);
                ViewBag.SickBalance = employee?.LeaveBalanceSick ?? 0;
                ViewBag.CasualBalance = employee?.LeaveBalanceCasual ?? 0;
                ViewBag.AnnualBalance = employee?.LeaveBalanceAnnual ?? 0;

                var employeeLeaves = await _leaveService.GetEmployeeLeavesAsync(userId);
                return View("EmployeeIndex", employeeLeaves);
            }
        }

        // POST: Leave/Apply
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(string type, DateTime startDate, DateTime endDate, string reason)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (leave, errorMessage) = await _leaveService.ApplyLeaveAsync(userId, type, startDate, endDate, reason);

            if (leave == null)
            {
                TempData["ErrorMessage"] = errorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = "Leave request submitted successfully. Awaiting approval.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Leave/Approve/5
        [HttpPost]
        [Authorize(Roles = "Admin,HR")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var approverName = User.Identity?.Name ?? "Admin/HR";
            var (leave, errorMessage) = await _leaveService.ApproveLeaveAsync(id, approverName);

            if (leave == null)
            {
                TempData["ErrorMessage"] = errorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = $"Leave request #{id} approved successfully.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Leave/Reject/5
        [HttpPost]
        [Authorize(Roles = "Admin,HR")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id)
        {
            var approverName = User.Identity?.Name ?? "Admin/HR";
            var (leave, errorMessage) = await _leaveService.RejectLeaveAsync(id, approverName);

            if (leave == null)
            {
                TempData["ErrorMessage"] = errorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = $"Leave request #{id} rejected.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
