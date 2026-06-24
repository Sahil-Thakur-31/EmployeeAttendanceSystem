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
    public interface IAttendanceService
    {
        Task<(Attendance? Attendance, string? ErrorMessage)> CheckInAsync(int employeeId, double latitude, double longitude, string workType);
        Task<(Attendance? Attendance, string? ErrorMessage)> CheckOutAsync(int employeeId, double latitude, double longitude);
        Task<List<Attendance>> GetEmployeeHistoryAsync(int employeeId);
        Task<List<Attendance>> GetAllHistoryAsync(DateTime? date = null);
        Task<Attendance?> GetTodayAttendanceAsync(int employeeId);
    }

    public class AttendanceService : IAttendanceService
    {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private const double OfficeDistanceLimitMeters = 200.0;

        public AttendanceService(AppDbContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<(Attendance? Attendance, string? ErrorMessage)> CheckInAsync(int employeeId, double latitude, double longitude, string workType)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return (null, "Employee not found.");
            if (employee.Status != "Active") return (null, "Employee account is not active.");

            // Check if already checked in today
            var today = DateTime.Today;
            var existingAttendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);

            if (existingAttendance != null && existingAttendance.CheckInTime != null)
            {
                return (null, "Already checked in for today.");
            }

            // Location Validation for Office Work Type
            if (workType.Equals("Office", StringComparison.OrdinalIgnoreCase))
            {
                double distance = CalculateDistance(latitude, longitude, employee.OfficeLatitude, employee.OfficeLongitude);
                if (distance > OfficeDistanceLimitMeters)
                {
                    return (null, $"Location verification failed. You are {distance:F1} meters away from the office. Office check-in must be within {OfficeDistanceLimitMeters} meters.");
                }
            }

            // Determine status (Late after 9:15 AM)
            var checkInTime = DateTime.Now;
            var status = "Present";
            var lateThreshold = today.AddHours(9).AddMinutes(15);
            if (checkInTime > lateThreshold && !workType.Equals("Field", StringComparison.OrdinalIgnoreCase))
            {
                status = "Late";
            }

            var attendance = new Attendance
            {
                EmployeeId = employeeId,
                Date = today,
                CheckInTime = checkInTime,
                CheckInLatitude = latitude,
                CheckInLongitude = longitude,
                WorkType = workType,
                Status = status
            };

            _context.Attendances.Add(attendance);
            
            // Add audit log
            var httpContext = _httpContextAccessor.HttpContext;
            var ip = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgent = httpContext?.Request?.Headers["User-Agent"].ToString() ?? "Unknown";

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "Attendance_CheckIn",
                Details = $"Employee {employee.FullName} checked in at {checkInTime.ToShortTimeString()} via {workType}. Coordinates: {latitude},{longitude}.",
                PerformedBy = employee.FullName,
                IpAddress = ip,
                UserAgent = userAgent
            });

            await _context.SaveChangesAsync();
            return (attendance, null);
        }

        public async Task<(Attendance? Attendance, string? ErrorMessage)> CheckOutAsync(int employeeId, double latitude, double longitude)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return (null, "Employee not found.");

            var today = DateTime.Today;
            var attendance = await _context.Attendances
                .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);

            if (attendance == null || attendance.CheckInTime == null)
            {
                return (null, "No check-in record found for today. Please check-in first.");
            }

            if (attendance.CheckOutTime != null)
            {
                return (null, "Already checked out for today.");
            }

            // Location Validation for Office Work Type on Check-Out
            if (attendance.WorkType.Equals("Office", StringComparison.OrdinalIgnoreCase))
            {
                double distance = CalculateDistance(latitude, longitude, employee.OfficeLatitude, employee.OfficeLongitude);
                if (distance > OfficeDistanceLimitMeters)
                {
                    return (null, $"Location verification failed. You are {distance:F1} meters away from the office. Office check-out must be within {OfficeDistanceLimitMeters} meters.");
                }
            }

            var checkOutTime = DateTime.Now;
            attendance.CheckOutTime = checkOutTime;
            attendance.CheckOutLatitude = latitude;
            attendance.CheckOutLongitude = longitude;

            // Calculate hours worked
            var duration = checkOutTime - attendance.CheckInTime.Value;
            attendance.WorkHours = Math.Round(duration.TotalHours, 2);

            // Audit log
            var httpContextOut = _httpContextAccessor.HttpContext;
            var ipOut = httpContextOut?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgentOut = httpContextOut?.Request?.Headers["User-Agent"].ToString() ?? "Unknown";

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "Attendance_CheckOut",
                Details = $"Employee {employee.FullName} checked out at {checkOutTime.ToShortTimeString()}. Work hours: {attendance.WorkHours:F2} hrs.",
                PerformedBy = employee.FullName,
                IpAddress = ipOut,
                UserAgent = userAgentOut
            });

            await _context.SaveChangesAsync();
            return (attendance, null);
        }

        public async Task<List<Attendance>> GetEmployeeHistoryAsync(int employeeId)
        {
            return await _context.Attendances
                .Where(a => a.EmployeeId == employeeId)
                .OrderByDescending(a => a.Date)
                .ToListAsync();
        }

        public async Task<List<Attendance>> GetAllHistoryAsync(DateTime? date = null)
        {
            var query = _context.Attendances.Include(a => a.Employee).AsQueryable();
            if (date.HasValue)
            {
                var targetDate = date.Value.Date;
                query = query.Where(a => a.Date == targetDate);
            }
            return await query.OrderByDescending(a => a.Date).ThenByDescending(a => a.CheckInTime).ToListAsync();
        }

        public async Task<Attendance?> GetTodayAttendanceAsync(int employeeId)
        {
            var today = DateTime.Today;
            return await _context.Attendances
                .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);
        }

        // Haversine formula to calculate distance in meters
        private double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
        {
            var R = 6371e3; // Earth radius in meters
            var phi1 = lat1 * Math.PI / 180;
            var phi2 = lat2 * Math.PI / 180;
            var deltaPhi = (lat2 - lat1) * Math.PI / 180;
            var deltaLambda = (lon2 - lon1) * Math.PI / 180;

            var a = Math.Sin(deltaPhi / 2) * Math.Sin(deltaPhi / 2) +
                    Math.Cos(phi1) * Math.Cos(phi2) *
                    Math.Sin(deltaLambda / 2) * Math.Sin(deltaLambda / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return R * c; // In meters
        }
    }
}
