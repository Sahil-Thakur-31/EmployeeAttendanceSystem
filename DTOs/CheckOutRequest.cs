using System.ComponentModel.DataAnnotations;

namespace EmployeeAttendanceSystem.DTOs
{
    public class CheckOutRequest
    {
        [Required]
        public double Latitude { get; set; }

        [Required]
        public double Longitude { get; set; }
    }
}
