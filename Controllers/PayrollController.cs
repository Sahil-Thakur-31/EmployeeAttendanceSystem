using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmployeeAttendanceSystem.Data;
using EmployeeAttendanceSystem.Services;

namespace EmployeeAttendanceSystem.Controllers
{
    [Authorize]
    public class PayrollController : Controller
    {
        private readonly IPayrollService _payrollService;
        private readonly AppDbContext _context;

        public PayrollController(IPayrollService payrollService, AppDbContext context)
        {
            _payrollService = payrollService;
            _context = context;
        }

        // GET: Payroll
        public async Task<IActionResult> Index(int? month, int? year)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdStr, out int userId);

            var filterMonth = month ?? DateTime.Today.Month;
            var filterYear = year ?? DateTime.Today.Year;

            ViewBag.SelectedMonth = filterMonth;
            ViewBag.SelectedYear = filterYear;

            if (role == "Admin" || role == "HR")
            {
                // List of all employees to show who has been processed
                var employees = await _context.Employees.Where(e => e.Status == "Active").ToListAsync();
                var processedPayrolls = await _payrollService.GetAllPayrollsAsync(filterMonth, filterYear);

                ViewBag.ProcessedPayrolls = processedPayrolls;
                ViewBag.MyPayrolls = await _payrollService.GetEmployeePayrollHistoryAsync(userId);
                return View("AdminIndex", employees);
            }
            else
            {
                var payrolls = await _payrollService.GetEmployeePayrollHistoryAsync(userId);
                return View("EmployeeIndex", payrolls);
            }
        }

        // POST: Payroll/Process
        [HttpPost]
        [Authorize(Roles = "Admin,HR")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Process(int employeeId, int month, int year)
        {
            var processedBy = User.Identity?.Name ?? "HR/Admin";
            var (payroll, errorMessage) = await _payrollService.ProcessPayrollAsync(employeeId, month, year, processedBy);

            if (payroll == null)
            {
                TempData["ErrorMessage"] = errorMessage;
            }
            else
            {
                TempData["SuccessMessage"] = $"Payroll processed successfully for Employee #{employeeId}.";
            }

            return RedirectToAction(nameof(Index), new { month, year });
        }

        // GET: Payroll/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdStr, out int userId);

            var payroll = await _context.Payrolls
                .Include(p => p.Employee)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (payroll == null) return NotFound();

            // Employee can only view their own payslip
            if (role == "Employee" && payroll.EmployeeId != userId)
            {
                return RedirectToAction("AccessDenied", "Account");
            }

            return View(payroll);
        }
    }
}
