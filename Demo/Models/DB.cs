using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Demo.Models
{
    public class DB : DbContext
    {
        public DB(DbContextOptions<DB> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<Classroom> Classrooms { get; set; }
        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<ClassroomStudent> ClassroomStudents { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. Configure Student-Classroom many-to-many relationship
            modelBuilder.Entity<ClassroomStudent>()
                .HasOne(cs => cs.Student)
                .WithMany(s => s.ClassroomStudents)
                .HasForeignKey(cs => cs.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ClassroomStudent>()
                .HasOne(cs => cs.Classroom)
                .WithMany(c => c.ClassroomStudents)
                .HasForeignKey(cs => cs.ClassroomId)
                .OnDelete(DeleteBehavior.Restrict);

            // 2. Configure AttendanceRecord relationships
            modelBuilder.Entity<AttendanceRecord>()
                .HasOne(ar => ar.Student)
                .WithMany()
                .HasForeignKey(ar => ar.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AttendanceRecord>()
                .HasOne(ar => ar.Classroom)
                .WithMany()
                .HasForeignKey(ar => ar.ClassroomId)
                .OnDelete(DeleteBehavior.Restrict);

            // 3. Configure Classroom foreign keys
            modelBuilder.Entity<Classroom>()
                .HasOne(c => c.Subject)
                .WithMany()
                .HasForeignKey(c => c.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Classroom>()
                .HasOne(c => c.Teacher)
                .WithMany()
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        }

    }

    public class User
    {
        [Key]
        public string Id { get; set; }

        public string Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string PasswordHash { get; set; }
        public string Role { get; set; } // Admin, Teacher, Student

        public string? PhotoPath { get; set; } // Path to profile photo

        public string Status { get; set; } = "Active"; // Active, Inactive, Suspended
    }

    public class Student : User
    {
        public int Grade { get; set; } // e.g., 1, 2, 3, etc.
        public string Stream { get; set; } // e.g., A, B, C

        public string ParentPhone { get; set; }

        public string ParentEmail { get; set; }

        public DateOnly EnrollmentDate { get; set; } // Date of enrollment
        public List<ClassroomStudent> ClassroomStudents { get; set; } = [];
    }

    public class Teacher : User
    {
        public string Qualification { get; set; }
        public string ?Department { get; set; }

        public List<Classroom> Classrooms { get; set; } = [];
    }

    public class Admin : User
    {
    }

    public class Subject
    {
        [Key]
        public int SubjectId { get; set; }
        public string Name { get; set; }
        public string SubjectCode { get; set; }
        public string Department { get; set; }
    }

    public class Classroom
    {
        [Key]
        public int ClassroomId { get; set; }

        public string GradeCode { get; set; } // e.g., 3A

        public int SubjectId { get; set; }
        public Subject Subject { get; set; }

        public string TeacherId { get; set; }
        public Teacher Teacher { get; set; }

        public DateTime Schedule { get; set; } // Date and Time for class

        public List<ClassroomStudent> ClassroomStudents { get; set; } = [];

        public string status { get; set; } = "Active"; // Active, Inactive, Suspended
    }

    public class ClassroomStudent
    {
        [Key]
        public int Id { get; set; }

        public int ClassroomId { get; set; }
        public Classroom Classroom { get; set; }

        public string StudentId { get; set; }
        public Student Student { get; set; }
    }

    public class AttendanceRecord
    {
        [Key]
        public int Id { get; set; }

        public int ClassroomId { get; set; }
        public Classroom Classroom { get; set; }

        public string StudentId { get; set; }
        public Student Student { get; set; }

        public DateTime Date { get; set; }
        public string Status { get; set; } // Present, Absent, Late, etc.
        public string? Reason { get; set; } // Optional for absence/late
    }
}
