using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OfficeOpenXml;
using EmployeeAttendanceSystem.Models;

namespace EmployeeAttendanceSystem.Services
{
    public interface IReportingService
    {
        byte[] GenerateAttendanceExcel(List<Attendance> attendances);
        string GenerateAttendanceCsv(List<Attendance> attendances);
        byte[] GeneratePayrollExcel(List<Payroll> payrolls, int month, int year);
    }

    public class ReportingService : IReportingService
    {
        public ReportingService()
        {
            // Set EPPlus license context
            ExcelPackage.License.SetNonCommercialPersonal("Antigravity Dev");
        }

        public byte[] GenerateAttendanceExcel(List<Attendance> attendances)
        {
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Attendance Report");

                // Headers
                worksheet.Cells[1, 1].Value = "Date";
                worksheet.Cells[1, 2].Value = "Employee Name";
                worksheet.Cells[1, 3].Value = "Email";
                worksheet.Cells[1, 4].Value = "Check-In";
                worksheet.Cells[1, 5].Value = "Check-Out";
                worksheet.Cells[1, 6].Value = "Hours Worked";
                worksheet.Cells[1, 7].Value = "Work Type";
                worksheet.Cells[1, 8].Value = "Status";

                // Format Headers
                using (var range = worksheet.Cells[1, 1, 1, 8])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                // Data Rows
                int row = 2;
                foreach (var att in attendances)
                {
                    worksheet.Cells[row, 1].Value = att.Date.ToString("yyyy-MM-dd");
                    worksheet.Cells[row, 2].Value = att.Employee?.FullName ?? "N/A";
                    worksheet.Cells[row, 3].Value = att.Employee?.Email ?? "N/A";
                    worksheet.Cells[row, 4].Value = att.CheckInTime?.ToString("hh:mm tt") ?? "N/A";
                    worksheet.Cells[row, 5].Value = att.CheckOutTime?.ToString("hh:mm tt") ?? "N/A";
                    worksheet.Cells[row, 6].Value = att.WorkHours;
                    worksheet.Cells[row, 7].Value = att.WorkType;
                    worksheet.Cells[row, 8].Value = att.Status;
                    row++;
                }

                worksheet.Cells.AutoFitColumns();
                return package.GetAsByteArray();
            }
        }

        public string GenerateAttendanceCsv(List<Attendance> attendances)
        {
            var csv = new StringBuilder();
            csv.AppendLine("Date,Employee Name,Email,Check-In,Check-Out,Hours Worked,Work Type,Status");

            foreach (var att in attendances)
            {
                var name = att.Employee?.FullName ?? "N/A";
                var email = att.Employee?.Email ?? "N/A";
                var checkIn = att.CheckInTime?.ToString("hh:mm tt") ?? "N/A";
                var checkOut = att.CheckOutTime?.ToString("hh:mm tt") ?? "N/A";

                csv.AppendLine($"{att.Date:yyyy-MM-dd},\"{name}\",\"{email}\",\"{checkIn}\",\"{checkOut}\",{att.WorkHours},{att.WorkType},{att.Status}");
            }

            return csv.ToString();
        }

        public byte[] GeneratePayrollExcel(List<Payroll> payrolls, int month, int year)
        {
            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add($"Payroll_{month}_{year}");

                // Title Banner
                worksheet.Cells[1, 1].Value = $"Payroll Statement - {month}/{year}";
                worksheet.Cells[1, 1, 1, 7].Merge = true;
                worksheet.Cells[1, 1].Style.Font.Size = 16;
                worksheet.Cells[1, 1].Style.Font.Bold = true;

                // Headers
                worksheet.Cells[3, 1].Value = "Employee Name";
                worksheet.Cells[3, 2].Value = "Email";
                worksheet.Cells[3, 3].Value = "Base Salary";
                worksheet.Cells[3, 4].Value = "Overtime Pay";
                worksheet.Cells[3, 5].Value = "Deductions";
                worksheet.Cells[3, 6].Value = "Net Salary";
                worksheet.Cells[3, 7].Value = "Processed Date";

                // Format Headers
                using (var range = worksheet.Cells[3, 1, 3, 7])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                // Data Rows
                int row = 4;
                foreach (var pr in payrolls)
                {
                    worksheet.Cells[row, 1].Value = pr.Employee?.FullName ?? "N/A";
                    worksheet.Cells[row, 2].Value = pr.Employee?.Email ?? "N/A";
                    
                    worksheet.Cells[row, 3].Value = pr.BaseSalary;
                    worksheet.Cells[row, 3].Style.Numberformat.Format = "$#,##0.00";

                    worksheet.Cells[row, 4].Value = pr.OvertimePay;
                    worksheet.Cells[row, 4].Style.Numberformat.Format = "$#,##0.00";

                    worksheet.Cells[row, 5].Value = pr.Deductions;
                    worksheet.Cells[row, 5].Style.Numberformat.Format = "$#,##0.00";

                    worksheet.Cells[row, 6].Value = pr.NetSalary;
                    worksheet.Cells[row, 6].Style.Numberformat.Format = "$#,##0.00";

                    worksheet.Cells[row, 7].Value = pr.ProcessedDate.ToString("yyyy-MM-dd");
                    row++;
                }

                worksheet.Cells.AutoFitColumns();
                return package.GetAsByteArray();
            }
        }
    }
}
