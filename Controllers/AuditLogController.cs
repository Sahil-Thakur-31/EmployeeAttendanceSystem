using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmployeeAttendanceSystem.Data;

namespace EmployeeAttendanceSystem.Controllers
{
    [Authorize(Roles = "Admin,HR")]
    public class AuditLogController : Controller
    {
        private readonly AppDbContext _context;
        private const int PageSize = 20;

        public AuditLogController(AppDbContext context)
        {
            _context = context;
        }

        // GET: AuditLog
        public async Task<IActionResult> Index(string searchString, string actionFilter, int page = 1)
        {
            if (page < 1) page = 1;

            var query = _context.AuditLogs.AsQueryable();

            // Search Filter
            if (!string.IsNullOrEmpty(searchString))
            {
                query = query.Where(l => l.PerformedBy.Contains(searchString) || 
                                         l.Details.Contains(searchString) || 
                                         l.Action.Contains(searchString));
            }

            // Action Type Filter
            if (!string.IsNullOrEmpty(actionFilter))
            {
                query = query.Where(l => l.Action == actionFilter);
            }

            // Distinct Action list for dropdown filters
            var actionTypes = await _context.AuditLogs
                .Select(l => l.Action)
                .Distinct()
                .OrderBy(a => a)
                .ToListAsync();

            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalItems / PageSize);
            if (totalPages < 1) totalPages = 1;
            if (page > totalPages) page = totalPages;

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            ViewBag.SearchString = searchString;
            ViewBag.ActionFilter = actionFilter;
            ViewBag.ActionTypes = actionTypes;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalCount = totalItems;

            return View(logs);
        }
    }
}
