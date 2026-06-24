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
    public interface ILeaveService
    {
        Task<(Leave? Leave, string? ErrorMessage)> ApplyLeaveAsync(int employeeId, string type, DateTime startDate, DateTime endDate, string reason);
        Task<(Leave? Leave, string? ErrorMessage)> ApproveLeaveAsync(int leaveId, string adminOrHrName);
        Task<(Leave? Leave, string? ErrorMessage)> RejectLeaveAsync(int leaveId, string adminOrHrName);
        Task<List<Leave>> GetEmployeeLeavesAsync(int employeeId);
        Task<List<Leave>> GetAllLeavesAsync();
    }

    public class LeaveService : ILeaveService
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LeaveService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<(Leave? Leave, string? ErrorMessage)> ApplyLeaveAsync(int employeeId, string type, DateTime startDate, DateTime endDate, string reason)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return (null, "Employee not found.");

            if (startDate.Date < DateTime.Today)
            {
                return (null, "Start date cannot be in the past.");
            }

            if (startDate.Date > endDate.Date)
            {
                return (null, "Start date must be before or equal to End date.");
            }

            // Calculate duration in days
            int durationDays = (endDate.Date - startDate.Date).Days + 1;

            // Check balance
            int currentBalance = type.ToLower() switch
            {
                "sick" => employee.LeaveBalanceSick,
                "casual" => employee.LeaveBalanceCasual,
                "annual" => employee.LeaveBalanceAnnual,
                _ => -1
            };

            if (currentBalance == -1)
            {
                return (null, "Invalid leave type. Allowed: Sick, Casual, Annual.");
            }

            if (currentBalance < durationDays)
            {
                return (null, $"Insufficient leave balance. You requested {durationDays} days of {type} leave, but only have {currentBalance} days remaining.");
            }

            var leaveRequest = new Leave
            {
                EmployeeId = employeeId,
                Type = type,
                StartDate = startDate.Date,
                EndDate = endDate.Date,
                Reason = reason,
                Status = "Pending",
                AppliedDate = DateTime.Now
            };

            _context.Leaves.Add(leaveRequest);
            
            var httpContext = _httpContextAccessor.HttpContext;
            var ip = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgent = httpContext?.Request?.Headers["User-Agent"].ToString() ?? "Unknown";

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "Leave_Applied",
                Details = $"Employee {employee.FullName} applied for {durationDays} day(s) of {type} leave (From {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}).",
                PerformedBy = employee.FullName,
                IpAddress = ip,
                UserAgent = userAgent
            });

            await _context.SaveChangesAsync();
            return (leaveRequest, null);
        }

        public async Task<(Leave? Leave, string? ErrorMessage)> ApproveLeaveAsync(int leaveId, string adminOrHrName)
        {
            var leave = await _context.Leaves.Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == leaveId);
            if (leave == null) return (null, "Leave request not found.");

            if (leave.Status != "Pending")
            {
                return (null, $"Leave request is already {leave.Status}.");
            }

            var employee = leave.Employee;
            if (employee == null) return (null, "Associated employee record not found.");

            int durationDays = (leave.EndDate.Date - leave.StartDate.Date).Days + 1;

            // Deduct balance
            switch (leave.Type.ToLower())
            {
                case "sick":
                    if (employee.LeaveBalanceSick < durationDays) return (null, "Employee does not have sufficient Sick leave balance.");
                    employee.LeaveBalanceSick -= durationDays;
                    break;
                case "casual":
                    if (employee.LeaveBalanceCasual < durationDays) return (null, "Employee does not have sufficient Casual leave balance.");
                    employee.LeaveBalanceCasual -= durationDays;
                    break;
                case "annual":
                    if (employee.LeaveBalanceAnnual < durationDays) return (null, "Employee does not have sufficient Annual leave balance.");
                    employee.LeaveBalanceAnnual -= durationDays;
                    break;
                default:
                    return (null, "Invalid leave type in database.");
            }

            leave.Status = "Approved";
            leave.ApprovedBy = adminOrHrName;

            var httpContextApp = _httpContextAccessor.HttpContext;
            var ipApp = httpContextApp?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgentApp = httpContextApp?.Request?.Headers["User-Agent"].ToString() ?? "Unknown";

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "Leave_Approved",
                Details = $"Leave request #{leave.Id} for {employee.FullName} ({durationDays} days of {leave.Type}) was approved.",
                PerformedBy = adminOrHrName,
                IpAddress = ipApp,
                UserAgent = userAgentApp
            });

            await _context.SaveChangesAsync();
            return (leave, null);
        }

        public async Task<(Leave? Leave, string? ErrorMessage)> RejectLeaveAsync(int leaveId, string adminOrHrName)
        {
            var leave = await _context.Leaves.Include(l => l.Employee).FirstOrDefaultAsync(l => l.Id == leaveId);
            if (leave == null) return (null, "Leave request not found.");

            if (leave.Status != "Pending")
            {
                return (null, $"Leave request is already {leave.Status}.");
            }

            leave.Status = "Rejected";
            leave.ApprovedBy = adminOrHrName;

            var employeeName = leave.Employee?.FullName ?? "Unknown";

            var httpContextRej = _httpContextAccessor.HttpContext;
            var ipRej = httpContextRej?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgentRej = httpContextRej?.Request?.Headers["User-Agent"].ToString() ?? "Unknown";

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "Leave_Rejected",
                Details = $"Leave request #{leave.Id} for {employeeName} ({leave.Type} leave) was rejected.",
                PerformedBy = adminOrHrName,
                IpAddress = ipRej,
                UserAgent = userAgentRej
            });

            await _context.SaveChangesAsync();
            return (leave, null);
        }

        public async Task<List<Leave>> GetEmployeeLeavesAsync(int employeeId)
        {
            return await _context.Leaves
                .Where(l => l.EmployeeId == employeeId)
                .OrderByDescending(l => l.AppliedDate)
                .ToListAsync();
        }

        public async Task<List<Leave>> GetAllLeavesAsync()
        {
            return await _context.Leaves
                .Include(l => l.Employee)
                .OrderByDescending(l => l.AppliedDate)
                .ToListAsync();
        }
    }
}
