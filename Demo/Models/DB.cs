using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Demo.Models;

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
    public DbSet<ClassSchedule> ClassSchedules { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ClassSchedule>()
            .HasOne(cs => cs.Classroom)
            .WithMany(c => c.ClassSchedules)
            .HasForeignKey(cs => cs.ClassroomId)
            .OnDelete(DeleteBehavior.Cascade);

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

        modelBuilder.Entity<Classroom>()
            .HasOne(c => c.Subject)
            .WithMany()
            .HasForeignKey(c => c.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Classroom>()
            .HasOne(c => c.Teacher)
            .WithMany(t => t.Classrooms)
            .HasForeignKey(c => c.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);
    }

}

public class User
{
    [Key]
    public string Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; }
    [MaxLength(100)]
    public string Email { get; set; }
    [MaxLength(100)]
    public string Hash { get; set; }
    [MaxLength(20)]

    public int Age { get; set; }
    public string Phone { get; set; }
    public string Role { get; set; } // Admin, Teacher, Student
    public char Gender { get; set; } // 'M' or 'F'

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
    // Keep existing property but change documentation
    // Comma-separated list of qualifications
    public string Qualification { get; set; }
    public string? Department { get; set; }
    
    public List<Classroom> Classrooms { get; set; } = [];
    
    // Helper method to get qualifications as a list
    [NotMapped]
    public List<string> QualificationList
    {
        get => Qualification?.Split(',').Select(q => q.Trim()).ToList() ?? [];
        set => Qualification = string.Join(", ", value);
    }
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

    public DateOnly Year { get; set; }

    public List<ClassSchedule> ClassSchedules { get; set; } = [];

    public List<ClassroomStudent> ClassroomStudents { get; set; } = [];


    public string Status { get; set; } = "Active"; // Active, Inactive, Suspended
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

public class ClassSchedule
{
    [Key]
    public int Id { get; set; }
    
    public int ClassroomId { get; set; }
    public Classroom Classroom { get; set; }
    
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    public TimeSpan Duration { get; set; } = TimeSpan.FromHours(1); // Default 1-hour classes
}
