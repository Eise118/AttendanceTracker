using Demo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Demo.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly DB db;

        public AdminController(DB db)
        {
            this.db = db;
        }

        public IActionResult Index()
        {
            return View();
        }

        // Get: Admin/Classroom
        public IActionResult ViewClasses()
        {
            var classrooms = db.Classrooms
                .Include(c => c.Teacher)
                .Include(c => c.Course)
                .Select(c => new ClassroomVM
                {
                    Id = c.Id,
                    Name = c.Name,
                    Period = c.Period,
                    TeacherId = c.TeacherId,
                    TeacherName = c.Teacher.Name,
                    ClassroomPlace = c.ClassroomPlace,
                    CourseId = c.CourseId,
                    CourseName = c.Course.Name
                })
                .ToList();

            return View(classrooms);
        }

        public IActionResult AddClasses()
        {
            var viewModel = new CreateClassroomVM
            {
                AvailableCourses = db.Courses
                    .Select(c => new SelectListItem
                    {
                        Value = c.Id.ToString(),
                        Text = $"{c.Name} ({c.CourseCode})"
                    })
                    .ToList(),

                AvailableTeachers = db.Teachers
                    .Select(t => new SelectListItem
                    {
                        Value = t.Id,
                        Text = t.Name
                    })
                    .ToList()
            };

            return View(viewModel);
        }

        // AJAX endpoint to get students by course
        [HttpGet]
        public IActionResult GetStudentsByCourse(int courseId)
        {
            Console.WriteLine($"GetStudentsByCourse called with courseId: {courseId}");
            
            var students = db.Students
                .Where(s => s.CourseId == courseId)
                .Select(s => new StudentSelectVM
                {
                    Id = s.Id,
                    Name = s.Name,
                    Email = s.Email,
                    IsSelected = false
                })
                .ToList();

            Console.WriteLine($"Found {students.Count} students for course {courseId}");
            
            foreach(var student in students)
            {
                Console.WriteLine($"Student: {student.Id} - {student.Name}");
            }

            return Json(students);
        }

        // POST: Admin/AddClasses
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddClasses(CreateClassroomVM model, List<DateTime> scheduledDates)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    if (scheduledDates == null || scheduledDates.Count == 0)
                    {
                        // Generate 14 weeks of dates if none provided
                        scheduledDates = GenerateClassSchedule(model.StartDate, model.ClassTime, model.DayOfWeek, 14);
                    }

                    // Create classrooms for all 14 weeks
                    List<DB.Classroom> createdClassrooms = new List<DB.Classroom>();
                    
                    foreach (var date in scheduledDates)
                    {
                        // Create the classroom with the specific date/time
                        var classroom = new DB.Classroom
                        {
                            Name = $"{model.Name} - {date:MMM dd}",
                            Period = date,
                            ClassroomPlace = model.ClassroomPlace,
                            CourseId = model.CourseId,
                            TeacherId = model.TeacherId
                        };

                        db.Classrooms.Add(classroom);
                        db.SaveChanges(); // Save to get the ID
                        createdClassrooms.Add(classroom);
                        
                        // Assign students to this classroom
                        if (model.SelectedStudentIds != null && model.SelectedStudentIds.Any())
                        {
                            foreach (var studentId in model.SelectedStudentIds)
                            {
                                db.ClassroomStudents.Add(new DB.ClassroomStudent
                                {
                                    ClassroomId = classroom.Id,
                                    StudentId = studentId
                                });
                            }
                        }
                    }
                    
                    db.SaveChanges();

                    TempData["Success"] = $"Created {scheduledDates.Count} classes for {model.Name} with {model.SelectedStudentIds?.Count ?? 0} students.";
                    return RedirectToAction(nameof(ViewClasses));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Error creating classroom: " + ex.Message);
                }
            }

            // If we got this far, something failed, redisplay form
            // Re-populate the dropdown lists
            model.AvailableCourses = db.Courses
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = $"{c.Name} ({c.CourseCode})"
                })
                .ToList();

            model.AvailableTeachers = db.Teachers
                .Select(t => new SelectListItem
                {
                    Value = t.Id,
                    Text = t.Name
                })
                .ToList();

            // Re-populate student list based on selected course
            if (model.CourseId > 0)
            {
                model.AvailableStudents = db.Students
                    .Where(s => s.CourseId == model.CourseId)
                    .Select(s => new StudentSelectVM
                    {
                        Id = s.Id,
                        Name = s.Name,
                        Email = s.Email,
                        IsSelected = model.SelectedStudentIds != null && model.SelectedStudentIds.Contains(s.Id)
                    })
                    .ToList();
            }

            return View(model);
        }
        
        // Helper method to generate 14-week schedule
        private List<DateTime> GenerateClassSchedule(DateTime startDate, DateTime classTime, DayOfWeek dayOfWeek, int weeks)
        {
            var result = new List<DateTime>();
            
            // Combine date and time
            var dateTime = new DateTime(
                startDate.Year, startDate.Month, startDate.Day, 
                classTime.Hour, classTime.Minute, 0
            );
            
            // Find the first occurrence of the specified day of week
            int daysUntilNextDay = ((int)dayOfWeek - (int)dateTime.DayOfWeek + 7) % 7;
            dateTime = dateTime.AddDays(daysUntilNextDay);
            
            // Generate dates for the specified number of weeks
            for (int i = 0; i < weeks; i++)
            {
                result.Add(dateTime);
                dateTime = dateTime.AddDays(7); // Add one week
            }
            
            return result;
        }
    }
}
