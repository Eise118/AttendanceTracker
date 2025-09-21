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
    public DbSet<ClassSession> ClassSessions { get; set; } 
    public DbSet<ClassroomStudent> ClassroomStudents { get; set; } 
    public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
    public DbSet<Term> Terms { get; set; }
    public DbSet<Department> Departments { get; set; } // Add this line
    public DbSet<ClassSchedule> ClassSchedules { get; set; }
    public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

    public DbSet<Donation> Donations { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Fix the Teacher to Department relationship
        modelBuilder.Entity<Teacher>()
            .HasOne(t => t.Department)
            .WithMany(d => d.Teachers)  // Reference the Teachers collection in Department
            .HasForeignKey(t => t.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Subject>()
            .HasOne(s => s.Department)
            .WithMany(d => d.Subjects)
            .HasForeignKey(s => s.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ClassroomStudent>()
            .HasOne(cs => cs.Student)
            .WithMany(s => s.ClassroomStudents)
            .HasForeignKey(cs => cs.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ClassroomStudent>()
            .HasOne(cs => cs.Classroom)
            .WithMany(cg => cg.Students)
            .HasForeignKey(cs => cs.ClassroomId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ClassSession>()
            .HasOne(cs => cs.Classroom)
            .WithMany(cg => cg.ClassSessions)
            .HasForeignKey(cs => cs.ClassroomId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ClassSession>()
            .HasOne(cs => cs.Subject)
            .WithMany()
            .HasForeignKey(cs => cs.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ClassSession>()
            .HasOne(cs => cs.Teacher)
            .WithMany(t => t.ClassSessions)
            .HasForeignKey(cs => cs.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ClassSession>()
            .HasOne(cs => cs.ClassSchedule)
            .WithMany(cs => cs.ClassSessions)
            .HasForeignKey(cs => cs.ClassScheduleId)
            .OnDelete(DeleteBehavior.Cascade); 

        modelBuilder.Entity<AttendanceRecord>()
            .HasOne(ar => ar.Student)
            .WithMany()
            .HasForeignKey(ar => ar.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<AttendanceRecord>()
            .HasOne(ar => ar.ClassSession)
            .WithMany()
            .HasForeignKey(ar => ar.ClassSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ClassSchedule>()
            .HasOne(cs => cs.Classroom)
            .WithMany()
            .HasForeignKey(cs => cs.ClassroomId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ClassSchedule>()
            .HasOne(cs => cs.Teacher)
            .WithMany()
            .HasForeignKey(cs => cs.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Donation>()
            .HasOne(d => d.Student)
            .WithMany(s => s.Donations)
            .HasForeignKey(d => d.UserId)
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
    public int Age { get; set; }
    public string Phone { get; set; }
    public string Role { get; set; } // Admin, Teacher, Student
    public char Gender { get; set; } // 'M' or 'F'

    public string? PhotoPath { get; set; }
    public string Status { get; set; } = "Active";
    public int FailedAttempts { get; set; } = 0;
    public DateTime? LockoutEnd { get; set; }
}

public class Student : User
{
    public int Grade { get; set; }
    public string ParentPhone { get; set; }
    public string ParentEmail { get; set; }
    public DateOnly EnrollmentDate { get; set; }

    public List<ClassroomStudent> ClassroomStudents { get; set; } = [];
    public List<Donation> Donations { get; set; } = [];
}

public class Teacher : User
{
    public string Qualification { get; set; }
    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public List<ClassSession> ClassSessions { get; set; } = [];

    [NotMapped]
    public List<string> QualificationList
    {
        get => Qualification?.Split(',').Select(q => q.Trim()).ToList() ?? [];
        set => Qualification = string.Join(", ", value);
    }
}

public class Admin : User { }

public class Subject
{
    [Key]
    public int SubjectId { get; set; }
    public string Name { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; }

}

public class Department
{
    [Key]
    public int DepartmentId { get; set; }
    public string Name { get; set; }

    // Navigation properties
    public List<Subject> Subjects { get; set; } = [];
    public List<Teacher> Teachers { get; set; } = []; 
}

public class Classroom
{
    [Key]
    public int Id { get; set; }

    public string GradeCode { get; set; } // e.g., 1A
    public DateOnly Year { get; set; }

    public List<ClassSession> ClassSessions { get; set; } = [];
    public List<ClassroomStudent> Students { get; set; } = [];

    public string Status { get; set; } = "Active";
}

public class ClassSchedule
{
    [Key]
    public int Id { get; set; }
    
    public int TermId { get; set; }
    public Term Term { get; set; }
    
    public int ClassroomId { get; set; }
    public Classroom Classroom { get; set; }
    
    public int SubjectId { get; set; }
    public Subject Subject { get; set; }
    
    public string TeacherId { get; set; }
    public Teacher Teacher { get; set; }
    
    public DayOfWeek DayOfWeek { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    
    public string Status { get; set; } = "Active";
    
    public List<ClassSession> ClassSessions { get; set; } = [];
}

public class ClassSession
{
    [Key]
    public int Id { get; set; }
    
    public int ClassScheduleId { get; set; }
    public ClassSchedule ClassSchedule { get; set; }
    
    public DateOnly SessionDate { get; set; }
    public bool IsCancelled { get; set; }
    public string? CancellationReason { get; set; }
    
    public int ClassroomId { get; set; }
    public Classroom Classroom { get; set; }
    
    public int SubjectId { get; set; }
    public Subject Subject { get; set; }
    
    public string TeacherId { get; set; }
    public Teacher Teacher { get; set; }
    public string? AttendanceCode { get; set; } 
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

    public int ClassSessionId { get; set; }
    public ClassSession ClassSession { get; set; }

    public string StudentId { get; set; }
    public Student Student { get; set; }

    public DateTime Date { get; set; }
    public string Status { get; set; } // Present, Absent, Late
    public string? Reason { get; set; }
}

public class Term
{
    [Key]
    public int Id { get; set; }
    public string Name { get; set; } 
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    
    public List<ClassSchedule> ClassSchedules { get; set; } = [];
}

public class PasswordResetToken
{
    [Key]
    public int Id { get; set; }

    public string Token { get; set; }
    public string Email { get; set; }
    public DateTime ExpirationDate { get; set; }
    public bool IsUsed { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Donation
{
    [Key]
    public int Id { get; set; }
    public string UserId { get; set; }
    public string Email { get; set; }
    public decimal Amount { get; set; }

    public DateTime Date { get; set; }

    public bool Paid { get; set; }
    public Student Student { get; set; }
 }
