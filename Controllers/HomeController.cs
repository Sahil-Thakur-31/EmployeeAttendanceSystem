using System;
using System.Diagnostics;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmployeeAttendanceSystem.Data;
using EmployeeAttendanceSystem.Models;

namespace EmployeeAttendanceSystem.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var role = User.FindFirst(ClaimTypes.Role)?.Value;
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            int.TryParse(userIdStr, out int userId);

            if (role == "Admin" || role == "HR")
            {
                // Admin / HR Dashboard data
                ViewBag.TotalEmployees = await _context.Employees.CountAsync();
                ViewBag.ActiveEmployees = await _context.Employees.CountAsync(e => e.Status == "Active");
                ViewBag.CheckedInToday = await _context.Attendances.CountAsync(a => a.Date == DateTime.Today && a.CheckInTime != null);
                ViewBag.PendingLeaves = await _context.Leaves.CountAsync(l => l.Status == "Pending");
                
                ViewBag.RecentAuditLogs = await _context.AuditLogs
                    .OrderByDescending(a => a.Timestamp)
                    .Take(7)
                    .ToListAsync();

                ViewBag.RecentAttendance = await _context.Attendances
                    .Include(a => a.Employee)
                    .OrderByDescending(a => a.Date)
                    .ThenByDescending(a => a.CheckInTime)
                    .Take(5)
                    .ToListAsync();

                var today = DateTime.Today;
                ViewBag.TodayAttendance = await _context.Attendances
                    .FirstOrDefaultAsync(a => a.EmployeeId == userId && a.Date == today);
            }
            else
            {
                // Employee Dashboard data
                var employee = await _context.Employees.FindAsync(userId);
                if (employee != null)
                {
                    ViewBag.EmployeeName = employee.FullName;
                    ViewBag.SickLeaves = employee.LeaveBalanceSick;
                    ViewBag.CasualLeaves = employee.LeaveBalanceCasual;
                    ViewBag.AnnualLeaves = employee.LeaveBalanceAnnual;
                    
                    var today = DateTime.Today;
                    ViewBag.TodayAttendance = await _context.Attendances
                        .FirstOrDefaultAsync(a => a.EmployeeId == userId && a.Date == today);
                    
                    ViewBag.RecentAttendance = await _context.Attendances
                        .Where(a => a.EmployeeId == userId)
                        .OrderByDescending(a => a.Date)
                        .Take(5)
                        .ToListAsync();
                    
                    ViewBag.RecentLeaves = await _context.Leaves
                        .Where(l => l.EmployeeId == userId)
                        .OrderByDescending(l => l.AppliedDate)
                        .Take(5)
                        .ToListAsync();
                }
            }

            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
