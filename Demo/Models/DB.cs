using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Demo.Models;

#nullable disable warnings

public class DB : DbContext
{
    public DB(DbContextOptions options) : base(options) { }

    // DbSet
    public DbSet<User> Users { get; set; }
    public DbSet<Student> Students { get; set; }

    public DbSet<Teacher> Teachers { get; set; }

    public DbSet<Admin> Admins { get; set; }

    public DbSet<Classroom> Classrooms { get; set; }

    public DbSet<Course> Courses { get; set; }

    public DbSet<AttendanceRecord> AttendanceRecords { get; set; }

    public DbSet<ClassroomStudent> ClassroomStudents { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ClassroomStudent>()
            .HasOne(cs => cs.Student)
            .WithMany(s => s.ClassroomStudent)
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
            .HasOne(c => c.Course)
            .WithMany()
            .HasForeignKey(c => c.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Classroom>()
            .HasOne(c => c.Teacher)
            .WithMany()
            .HasForeignKey(c => c.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

    }

    // Entity Classes -------------------------------------------------------------


    public class User
    {
        [Key, MaxLength(10)]
        public string Id { get; set; }
        [MaxLength(100)]
        public string Name { get; set; }
        [MaxLength(100)]
        public string Email { get; set; }
        [MaxLength(100)]
        public string Hash { get; set; }
        [MaxLength(20)]
        public string Phone { get; set; }
        [MaxLength(1)]
        public char Gender { get; set; } // 'M' or 'F'
        public string? PhotoURL { get; set; }

        public string Status { get; set; } = "Active"; // "Active", "Inactive", "Suspended"
        public string Role => GetType().Name;
    }
    public class Student : User
    {
        // Column

        // FK
        public int CourseId { get; set; }

        public Course Course { get; set; }

        public List<ClassroomStudent> ClassroomStudent { get; set; } = [];

        public DateTime EnrollmentDate { get; set; }

        public string Group { get; set; } // G2, G2



    }

    public class Teacher : User
    {

    }

    public class Admin : User
    {

    }

    public class Classroom
    {
        // Column
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(100)]
        public string Name { get; set; }

        public DateTime Period { get; set; }

        public string ClassroomPlace { get; set; } 

        // FK
        public int CourseId { get; set; }
        public Course Course { get; set; }

        public string TeacherId { get; set; }

        public Teacher Teacher { get; set; }

        [MaxLength(6)]
        public string AttendancCode { get; set; } 
        // Navigation
        public List<ClassroomStudent> ClassroomStudents { get; set; } = [];

    }


    public class Course
    {
        // Column
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        [MaxLength(100)]
        public string Name { get; set; }

        [MaxLength(3)]
        public string CourseCode { get; set; }

        public List<Student> Students { get; set; } = [];  
    }


    public class AttendanceRecord
    {
        // Column
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string Status { get; set; } // "Present", "Absent", "Late"

        // FK
        public int ClassroomId { get; set; }
        public string StudentId { get; set; }

        public Student Student { get; set; }
        public Classroom Classroom { get; set; }

    }

    public class ClassroomStudent
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public string StudentId { get; set; }
        public Student Student { get; set; }

        public int ClassroomId { get; set; }
        public Classroom Classroom { get; set; }

    }


}




