using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmployeeAttendanceSystem.Data;
using EmployeeAttendanceSystem.Models;
using EmployeeAttendanceSystem.Services;

namespace EmployeeAttendanceSystem.Controllers
{
    [Authorize(Roles = "Admin,HR")]
    public class EmployeeController : Controller
    {
        private readonly AppDbContext _context;

        public EmployeeController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Employee
        public async Task<IActionResult> Index(string searchString, string roleFilter)
        {
            var query = _context.Employees.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(e => e.FirstName.Contains(searchString) || 
                                         e.LastName.Contains(searchString) || 
                                         e.Email.Contains(searchString));
            }

            if (!string.IsNullOrEmpty(roleFilter))
            {
                query = query.Where(e => e.Role == roleFilter);
            }

            ViewBag.SearchString = searchString;
            ViewBag.RoleFilter = roleFilter;

            return View(await query.ToListAsync());
        }

        // GET: Employee/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(m => m.Id == id);
            if (employee == null) return NotFound();

            return View(employee);
        }

        // GET: Employee/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Employee/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("FirstName,LastName,Email,Role,Status,BaseSalary,OfficeLatitude,OfficeLongitude,LeaveBalanceSick,LeaveBalanceCasual,LeaveBalanceAnnual,JobTitle,Department,JoiningDate,PhoneNumber")] Employee employee, string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 6)
            {
                ModelState.AddModelError("PasswordHash", "Password is required and must be at least 6 characters.");
            }

            if (await _context.Employees.AnyAsync(e => e.Email == employee.Email))
            {
                ModelState.AddModelError("Email", "Email already exists in system.");
            }

            if (ModelState.IsValid)
            {
                employee.PasswordHash = PasswordHasher.HashPassword(password);
                _context.Add(employee);

                var actor = User.Identity?.Name ?? "System";
                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "Employee_Created",
                    Details = $"Created employee: {employee.FullName} ({employee.Email}) with role {employee.Role}.",
                    PerformedBy = actor
                });

                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(employee);
        }

        // GET: Employee/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null) return NotFound();

            return View(employee);
        }

        // POST: Employee/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,FirstName,LastName,Email,Role,Status,BaseSalary,OfficeLatitude,OfficeLongitude,LeaveBalanceSick,LeaveBalanceCasual,LeaveBalanceAnnual,FailedLoginAttempts,LockoutEnd,PasswordHash,JobTitle,Department,JoiningDate,PhoneNumber")] Employee employee, string? newPassword)
        {
            if (id != employee.Id) return NotFound();

            // Validate duplicate email
            if (await _context.Employees.AnyAsync(e => e.Email == employee.Email && e.Id != id))
            {
                ModelState.AddModelError("Email", "Email already exists in system.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // If a new password is set, hash and overwrite
                    if (!string.IsNullOrEmpty(newPassword))
                    {
                        if (newPassword.Length < 6)
                        {
                            ModelState.AddModelError(string.Empty, "New password must be at least 6 characters.");
                            return View(employee);
                        }
                        employee.PasswordHash = PasswordHasher.HashPassword(newPassword);
                    }

                    _context.Update(employee);

                    var actor = User.Identity?.Name ?? "System";
                    _context.AuditLogs.Add(new AuditLog
                    {
                        Action = "Employee_Edited",
                        Details = $"Updated details for employee: {employee.FullName} ({employee.Email}). Status: {employee.Status}, Role: {employee.Role}.",
                        PerformedBy = actor
                    });

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.Id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(employee);
        }

        // GET: Employee/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var employee = await _context.Employees
                .FirstOrDefaultAsync(m => m.Id == id);
            if (employee == null) return NotFound();

            return View(employee);
        }

        // POST: Employee/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var employee = await _context.Employees.FindAsync(id);
            if (employee != null)
            {
                var actor = User.Identity?.Name ?? "System";
                _context.AuditLogs.Add(new AuditLog
                {
                    Action = "Employee_Deleted",
                    Details = $"Deleted employee record: {employee.FullName} ({employee.Email}).",
                    PerformedBy = actor
                });

                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool EmployeeExists(int id)
        {
            return _context.Employees.Any(e => e.Id == id);
        }
    }
}
