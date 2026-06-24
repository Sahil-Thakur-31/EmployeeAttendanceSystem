using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using EmployeeAttendanceSystem.Data;
using EmployeeAttendanceSystem.Models;

namespace EmployeeAttendanceSystem.Services
{
    public interface IAuthService
    {
        Task<(Employee? Employee, string? ErrorMessage)> AuthenticateAsync(string email, string password);
        string GenerateJwtToken(Employee employee);
    }

    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuthService(AppDbContext context, IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<(Employee? Employee, string? ErrorMessage)> AuthenticateAsync(string email, string password)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            var ip = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";
            var userAgent = httpContext?.Request?.Headers["User-Agent"].ToString() ?? "Unknown";

            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Email == email);

            if (employee == null)
            {
                // Log failed attempt for non-existent email
                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "Auth_Failed",
                    Details = $"Failed login attempt for non-existent email: {email}",
                    PerformedBy = "Anonymous",
                    IpAddress = ip,
                    UserAgent = userAgent
                });
                await _context.SaveChangesAsync();
                return (null, "Invalid email or password.");
            }

            // Check if status is suspended
            if (employee.Status.Equals("Suspended", StringComparison.OrdinalIgnoreCase))
            {
                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "Auth_Suspended",
                    Details = $"Login blocked for suspended account: {employee.Email}",
                    PerformedBy = employee.FullName,
                    IpAddress = ip,
                    UserAgent = userAgent
                });
                await _context.SaveChangesAsync();
                return (null, "Your account has been suspended. Please contact Admin/HR.");
            }

            // Check if account is locked out
            if (employee.LockoutEnd.HasValue && employee.LockoutEnd.Value > DateTime.UtcNow)
            {
                var remainingMinutes = Math.Ceiling((employee.LockoutEnd.Value - DateTime.UtcNow).TotalMinutes);
                return (null, $"Account locked due to multiple failed login attempts. Try again in {remainingMinutes} minutes.");
            }

            // Verify password
            if (!PasswordHasher.VerifyPassword(password, employee.PasswordHash))
            {
                employee.FailedLoginAttempts++;
                
                if (employee.FailedLoginAttempts >= 3)
                {
                    employee.LockoutEnd = DateTime.UtcNow.AddMinutes(15);
                    _context.AuditLogs.Add(new AuditLog
                    {
                        Action = "Auth_Lockout",
                        Details = $"Account locked for 15 minutes due to 3 failed attempts: {employee.Email}",
                        PerformedBy = employee.FullName,
                        IpAddress = ip,
                        UserAgent = userAgent
                    });
                    await _context.SaveChangesAsync();
                    return (null, "Account locked due to 3 failed login attempts. Account will remain locked for 15 minutes.");
                }

                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "Auth_Failed",
                    Details = $"Failed password attempt for email: {employee.Email} (Attempt {employee.FailedLoginAttempts} of 3)",
                    PerformedBy = employee.FullName,
                    IpAddress = ip,
                    UserAgent = userAgent
                });
                await _context.SaveChangesAsync();
                return (null, $"Invalid email or password. Attempt {employee.FailedLoginAttempts} of 3.");
            }

            // Reset lockout counters on successful login
            employee.FailedLoginAttempts = 0;
            employee.LockoutEnd = null;

            _context.AuditLogs.Add(new AuditLog
            {
                Action = "Auth_LoginSuccess",
                Details = $"Successfully authenticated employee: {employee.FullName} ({employee.Email})",
                PerformedBy = employee.FullName,
                IpAddress = ip,
                UserAgent = userAgent
            });

            await _context.SaveChangesAsync();
            return (employee, null);
        }

        public string GenerateJwtToken(Employee employee)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtKey = _configuration["Jwt:Key"] ?? "SUPER_SECRET_KEY_JWT_AUTHENTICATION_SYSTEM_2026_LONG_SECRET_KEY";
            var key = Encoding.ASCII.GetBytes(jwtKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, employee.Id.ToString()),
                    new Claim(ClaimTypes.Name, employee.FullName),
                    new Claim(ClaimTypes.Email, employee.Email),
                    new Claim(ClaimTypes.Role, employee.Role)
                }),
                Expires = DateTime.UtcNow.AddHours(2),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Issuer = _configuration["Jwt:Issuer"] ?? "EmployeeAttendanceSystem",
                Audience = _configuration["Jwt:Audience"] ?? "EmployeeAttendanceSystem"
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
