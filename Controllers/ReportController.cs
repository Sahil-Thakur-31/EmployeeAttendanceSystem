using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EmployeeAttendanceSystem.Services;

namespace EmployeeAttendanceSystem.Controllers
{
    [Authorize(Roles = "Admin,HR")]
    public class ReportController : Controller
    {
        private readonly IAttendanceService _attendanceService;
        private readonly IPayrollService _payrollService;
        private readonly IReportingService _reportingService;

        public ReportController(
            IAttendanceService attendanceService,
            IPayrollService payrollService,
            IReportingService reportingService)
        {
            _attendanceService = attendanceService;
            _payrollService = payrollService;
            _reportingService = reportingService;
        }

        // GET: Report
        public IActionResult Index()
        {
            ViewBag.SelectedMonth = DateTime.Today.Month;
            ViewBag.SelectedYear = DateTime.Today.Year;
            return View();
        }

        // GET: Report/ExportAttendanceExcel
        [HttpGet]
        public async Task<IActionResult> ExportAttendanceExcel(DateTime? date)
        {
            var attendances = await _attendanceService.GetAllHistoryAsync(date);
            var fileBytes = _reportingService.GenerateAttendanceExcel(attendances);
            
            var dateStr = date?.ToString("yyyy-MM-dd") ?? "AllTime";
            var fileName = $"AttendanceReport_{dateStr}.xlsx";
            
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        // GET: Report/ExportAttendanceCsv
        [HttpGet]
        public async Task<IActionResult> ExportAttendanceCsv(DateTime? date)
        {
            var attendances = await _attendanceService.GetAllHistoryAsync(date);
            var csvContent = _reportingService.GenerateAttendanceCsv(attendances);
            
            var dateStr = date?.ToString("yyyy-MM-dd") ?? "AllTime";
            var fileName = $"AttendanceReport_{dateStr}.csv";
            var fileBytes = System.Text.Encoding.UTF8.GetBytes(csvContent);

            return File(fileBytes, "text/csv", fileName);
        }

        // GET: Report/ExportPayrollExcel
        [HttpGet]
        public async Task<IActionResult> ExportPayrollExcel(int month, int year)
        {
            var payrolls = await _payrollService.GetAllPayrollsAsync(month, year);
            var fileBytes = _reportingService.GeneratePayrollExcel(payrolls, month, year);
            
            var fileName = $"PayrollReport_{month}_{year}.xlsx";
            
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
    }
}
