using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using EmployeeAttendanceSystem.Data;
using EmployeeAttendanceSystem.Models;

namespace EmployeeAttendanceSystem.Middleware
{
    public class ExceptionAndLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionAndLoggingMiddleware> _logger;

        public ExceptionAndLoggingMiddleware(RequestDelegate next, ILogger<ExceptionAndLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, AppDbContext dbContext)
        {
            try
            {
                // Track request details for logging (optional, could write log here)
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unhandled exception occurred during request execution.");
                
                // Write audit log entry for system errors
                try
                {
                    var user = context.User?.Identity?.Name ?? "System / Anonymous";
                    dbContext.AuditLogs.Add(new AuditLog
                    {
                        Action = "System_Error",
                        Details = $"Unhandled exception: {ex.Message}. Path: {context.Request.Path}",
                        PerformedBy = user,
                        Timestamp = DateTime.Now,
                        IpAddress = context.Connection.RemoteIpAddress?.ToString() ?? "Unknown",
                        UserAgent = context.Request.Headers["User-Agent"].ToString()
                    });
                    await dbContext.SaveChangesAsync();
                }
                catch
                {
                    // Fail silently for DB write failures during crash handling
                }

                // Rethrow or return a custom error page
                if (context.Request.Path.StartsWithSegments("/api"))
                {
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new { Error = "An internal server error occurred." });
                }
                else
                {
                    // Redirect to standard error page or set code
                    context.Response.Redirect("/Home/Error");
                }
            }
        }
    }
}
