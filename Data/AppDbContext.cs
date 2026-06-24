using Microsoft.EntityFrameworkCore;
using EmployeeAttendanceSystem.Models;
using System;
using System.Security.Cryptography;
using System.Text;

namespace EmployeeAttendanceSystem.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Employee> Employees { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<Leave> Leaves { get; set; }
        public DbSet<Payroll> Payrolls { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Cascade delete rule
            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Employee)
                .WithMany()
                .HasForeignKey(a => a.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Leave>()
                .HasOne(l => l.Employee)
                .WithMany()
                .HasForeignKey(l => l.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Payroll>()
                .HasOne(p => p.Employee)
                .WithMany()
                .HasForeignKey(p => p.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Hash method
            string HashPassword(string password)
            {
                using var sha256 = SHA256.Create();
                var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(bytes);
            }

            // Seed Roles / Default Employees
            modelBuilder.Entity<Employee>().HasData(
                new Employee
                {
                    Id = 1,
                    FirstName = "System",
                    LastName = "Administrator",
                    Email = "admin@company.com",
                    PasswordHash = HashPassword("Admin@123"),
                    Role = "Admin",
                    Status = "Active",
                    JobTitle = "System Administrator",
                    Department = "IT Operations",
                    JoiningDate = new DateTime(2025, 6, 1, 0, 0, 0, DateTimeKind.Local),
                    PhoneNumber = "+1-555-0101",
                    OfficeLatitude = 12.971598,
                    OfficeLongitude = 77.594566,
                    LeaveBalanceSick = 10,
                    LeaveBalanceCasual = 15,
                    LeaveBalanceAnnual = 20,
                    BaseSalary = 120000
                },
                new Employee
                {
                    Id = 2,
                    FirstName = "HR",
                    LastName = "Manager",
                    Email = "hr@company.com",
                    PasswordHash = HashPassword("HR@123"),
                    Role = "HR",
                    Status = "Active",
                    JobTitle = "Human Resources Manager",
                    Department = "Human Resources",
                    JoiningDate = new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Local),
                    PhoneNumber = "+1-555-0102",
                    OfficeLatitude = 12.971598,
                    OfficeLongitude = 77.594566,
                    LeaveBalanceSick = 10,
                    LeaveBalanceCasual = 15,
                    LeaveBalanceAnnual = 20,
                    BaseSalary = 80000
                },
                new Employee
                {
                    Id = 3,
                    FirstName = "John",
                    LastName = "Doe",
                    Email = "emp@company.com",
                    PasswordHash = HashPassword("Emp@123"),
                    Role = "Employee",
                    Status = "Active",
                    JobTitle = "Senior Software Engineer",
                    Department = "Engineering",
                    JoiningDate = new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Local),
                    PhoneNumber = "+1-555-0103",
                    OfficeLatitude = 12.971598,
                    OfficeLongitude = 77.594566,
                    LeaveBalanceSick = 10,
                    LeaveBalanceCasual = 15,
                    LeaveBalanceAnnual = 20,
                    BaseSalary = 50000
                }
            );
        }
    }
}
