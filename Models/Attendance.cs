using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeAttendanceSystem.Models
{
    public class Attendance
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        [ForeignKey("EmployeeId")]
        public Employee? Employee { get; set; }

        [Required]
        public DateTime Date { get; set; }

        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }

        public double? CheckInLatitude { get; set; }
        public double? CheckInLongitude { get; set; }

        public double? CheckOutLatitude { get; set; }
        public double? CheckOutLongitude { get; set; }

        [Required]
        [StringLength(20)]
        public string WorkType { get; set; } = "Office"; // Office, Remote, Field

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Present"; // Present, Late, Absent, Half-Day

        public double WorkHours { get; set; } = 0.0;
    }
}
