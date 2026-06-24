using System;
using System.ComponentModel.DataAnnotations;

namespace EmployeeAttendanceSystem.Models
{
    public class Employee
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = "Employee"; // Admin, HR, Employee

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Active"; // Active, Suspended

        [Required]
        [StringLength(100)]
        public string JobTitle { get; set; } = "Staff Member";

        [Required]
        [StringLength(100)]
        public string Department { get; set; } = "Operations";

        [Required]
        public DateTime JoiningDate { get; set; } = DateTime.Now;

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        // Office Geolocation (Default setup for Bangalore Office as reference)
        public double OfficeLatitude { get; set; } = 12.971598;
        public double OfficeLongitude { get; set; } = 77.594566;

        // Login Lockout attributes (Shield Pattern)
        public int FailedLoginAttempts { get; set; } = 0;
        public DateTime? LockoutEnd { get; set; }

        // Leave Balances
        public int LeaveBalanceSick { get; set; } = 10;
        public int LeaveBalanceCasual { get; set; } = 15;
        public int LeaveBalanceAnnual { get; set; } = 20;

        // Salary Metadata
        public decimal BaseSalary { get; set; } = 50000;

        public string FullName => $"{FirstName} {LastName}";
    }
}
