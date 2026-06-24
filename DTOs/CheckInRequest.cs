using System.ComponentModel.DataAnnotations;

namespace EmployeeAttendanceSystem.DTOs
{
    public class CheckInRequest
    {
        [Required]
        public double Latitude { get; set; }

        [Required]
        public double Longitude { get; set; }

        [Required]
        public string WorkType { get; set; } = "Office"; // Office, Remote, Field
    }
}
