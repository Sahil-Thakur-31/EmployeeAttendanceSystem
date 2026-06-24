using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmployeeAttendanceSystem.Data;

namespace EmployeeAttendanceSystem.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,HR")]
    public class AuditLogApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AuditLogApiController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("recent")]
        public async Task<IActionResult> GetRecentLogs()
        {
            var logs = await _context.AuditLogs
                .OrderByDescending(l => l.Timestamp)
                .Take(7)
                .ToListAsync();

            var result = logs.Select(l => new
            {
                l.Id,
                l.Action,
                l.Details,
                l.PerformedBy,
                TimeAgo = GetTimeAgo(l.Timestamp),
                l.IpAddress
            });

            return Ok(result);
        }

        private string GetTimeAgo(DateTime dateTime)
        {
            var span = DateTime.Now - dateTime;
            if (span.TotalMinutes < 1) return "Just now";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes}m ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours}h ago";
            return dateTime.ToString("MMM dd, yyyy");
        }
    }
}
