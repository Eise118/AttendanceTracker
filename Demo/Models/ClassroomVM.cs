using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Demo.Models
{
    public class ClassroomVM
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; }

        [Required]
        public DateTime Period { get; set; }

        [Required]
        public string TeacherId { get; set; }
    }
}
