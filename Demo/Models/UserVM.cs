using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Demo.Models
{
    public class UserVM
    {
        [Required]
        [StringLength(10)]
        [RegularExpression(@"^\d{2}[A-Z]{3}\d{5}$", ErrorMessage = "Invalid {0}.")]
        [Remote("CheckUserId", "User", ErrorMessage = "User ID already exists.")]
        public string Id { get; set; }

        [Required]
        [StringLength(50, MinimumLength = 10, ErrorMessage = "Follow IC/Passport Name ")]
        public string Name { get; set; }

        [Required]
        [EmailAddress(ErrorMessage = "Invalid Email Address.")]
        [StringLength(100)]
        public string Email { get; set; }

        [Required]
        [DataType(DataType.Password)]
        [StringLength(20, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 20 characters.")]
        public string Password { get; set; }

        [Required]
        public string Role { get; set; } // "Student", "Teacher", "Admin"

        // For Student and Teacher null field
        public string? CourseId { get; set; } // For students
        public IFormFile? Photo { get; set; }
    }
}
