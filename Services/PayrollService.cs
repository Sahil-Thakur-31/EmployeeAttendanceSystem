using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using EmployeeAttendanceSystem.Data;
using EmployeeAttendanceSystem.Models;

namespace EmployeeAttendanceSystem.Services
{
    public interface IPayrollService
    {
        Task<(Payroll? Payroll, string? ErrorMessage)> ProcessPayrollAsync(int employeeId, int month, int year, string processedByName);
        Task<List<Payroll>> GetEmployeePayrollHistoryAsync(int employeeId);
        Task<List<Payroll>> GetAllPayrollsAsync(int month, int year);
    }

    public class PayrollService : IPayrollService
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public PayrollService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<(Payroll? Payroll, string? ErrorMessage)> ProcessPayrollAsync(int employeeId, int month, int year, string processedByName)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return (null, "Employee not found.");

            // Check if payroll already processed for this month/year
            var existingPayroll = await _context.Payrolls
                .FirstOrDefaultAsync(p => p.EmployeeId == employeeId && p.Month == month && p.Year == year);

            if (existingPayroll != null)
            {
                return (null, $"Payroll has already been processed for {employee.FullName} for {month}/{year}.");
            }

            // Define payroll constants
            decimal baseSalary = employee.BaseSalary;
            int totalWorkDaysInMonth = 22; // Assumed average working days
            decimal dailyRate = baseSalary / totalWorkDaysInMonth;
            decimal hourlyRate = baseSalary / 160; // Assumed 160 working hours
            decimal overtimeHourlyRate = hourlyRate * 1.5m;

            // Gather check-in records for the target month
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1).AddDays(-1);

            var attendances = await _context.Attendances
                .Where(a => a.EmployeeId == employeeId && a.Date >= startDate && a.Date <= endDate)
                .ToListAsync();

            // Gather approved leaves in the target month
            var leaves = await _context.Leaves
                .Where(l => l.EmployeeId == employeeId && l.Status == "Approved" &&
                            ((l.StartDate <= endDate && l.EndDate >= startDate)))
                .ToListAsync();

            // Calculate overtime
            double totalOvertimeHours = 0;
            foreach (var att in attendances)
            {
                if (att.WorkHours > 8.0)
                {
                    totalOvertimeHours += (att.WorkHours - 8.0);
                }
            }
            decimal overtimePay = (decimal)totalOvertimeHours * overtimeHourlyRate;

            // Calculate absent days (working days where employee didn't check in and has no approved leave)
            int absentCount = 0;
            for (var day = startDate; day <= endDate; day = day.AddDays(1))
            {
                // Skip weekends
                if (day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday)
                {
                    continue;
                }

                // Check attendance
                bool hasCheckedIn = attendances.Any(a => a.Date == day.Date && a.CheckInTime != null);
                if (hasCheckedIn) continue;

                // Check approved leave
                bool isOnLeave = leaves.Any(l => day.Date >= l.StartDate.Date && day.Date <= l.EndDate.Date);
                if (isOnLeave) continue;

                absentCount++;
            }

            decimal deductions = absentCount * dailyRate;

            // Cap deductions to basic salary so net salary doesn't go below 0
            if (deductions > baseSalary)
            {
                deductions = baseSalary;
            }

            decimal netSalary = baseSalary + overtimePay - deductions;

            var payroll = new Payroll
            {
                EmployeeId = employeeId,
                Month = month,
                Year = year,
                BaseSalary = baseSalary,
                OvertimePay = Math.Round(overtimePay, 2),
                Deductions = Math.Round(deductions, 2),
                NetSalary = Math.Round(netSalary, 2),
                ProcessedDate = DateTime.Now
            };

            _context.Payrolls.Add(payroll);

            var httpContext = _httpContextAccessor.HttpContext;
            var ip = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgent = httpContext?.Request?.Headers["User-Agent"].ToString() ?? "Unknown";

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "Payroll_Processed",
                Details = $"Processed payroll for {employee.FullName} for {month}/{year}. Net: ${payroll.NetSalary:F2} (Base: ${baseSalary:F2}, OT: ${payroll.OvertimePay:F2}, Deductions: ${payroll.Deductions:F2}).",
                PerformedBy = processedByName,
                IpAddress = ip,
                UserAgent = userAgent
            });

            await _context.SaveChangesAsync();
            return (payroll, null);
        }

        public async Task<List<Payroll>> GetEmployeePayrollHistoryAsync(int employeeId)
        {
            return await _context.Payrolls
                .Where(p => p.EmployeeId == employeeId)
                .OrderByDescending(p => p.Year)
                .ThenByDescending(p => p.Month)
                .ToListAsync();
        }

        public async Task<List<Payroll>> GetAllPayrollsAsync(int month, int year)
        {
            return await _context.Payrolls
                .Include(p => p.Employee)
                .Where(p => p.Month == month && p.Year == year)
                .OrderBy(p => p.Employee != null ? p.Employee.LastName : "")
                .ToListAsync();
        }
    }
}
