using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Demo.Models
{
    public class AttendanceRecordVM 
    {
        [Required]
        public DateTime Date { get; set; }

        [Required]
        public string Status { get; set; } // "Present", "Absent", "Late"

        [Required]
        public int ClassroomId { get; set; }

        [Required]
        public string StudentId { get; set; }
    }
}
