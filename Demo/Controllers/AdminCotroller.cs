using Demo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Demo.Controllers;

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
        // Dashboard stats
        ViewBag.StudentCount = db.Students.Count();
        ViewBag.TeacherCount = db.Teachers.Count();
        ViewBag.ClassroomCount = db.Classrooms.Count();
        ViewBag.SubjectCount = db.Subjects.Count();
        
        return View();
    }

    // Get: Admin/ViewClasses
    public IActionResult ViewClasses()
    {
        var classrooms = db.Classrooms
            .Include(c => c.Teacher)
            .Include(c => c.Subject)
            .Select(c => new ClassroomVM
            {
                ClassroomId = c.ClassroomId,
                GradeCode = c.GradeCode,
                SubjectId = c.SubjectId,
                SubjectName = c.Subject.Name,
                TeacherId = c.TeacherId,
                TeacherName = c.Teacher.Name,
                Schedule = c.Schedule,
                Status = c.status
            })
            .ToList();

        return View(classrooms);
    }

    // GET: Admin/AddClasses
    public IActionResult AddClasses()
    {
        var viewModel = new CreateClassroomVM
        {
            AvailableSubjects = db.Subjects
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectId.ToString(),
                    Text = $"{s.Name} ({s.SubjectCode})"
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

    // AJAX endpoint for student search by grade/stream
    [HttpGet]
    public IActionResult GetStudentsByGrade(int grade, string stream)
    {
        var students = db.Students
            .Where(s => s.Grade == grade && s.Stream == stream)
            .Select(s => new StudentSelectVM
            {
                Id = s.Id,
                Name = s.Name,
                Email = s.Email,
                Grade = s.Grade,
                Stream = s.Stream,
                EnrollmentDate = s.EnrollmentDate,
                IsSelected = false
            })
            .ToList();

        return Json(students);
    }
    
    // AJAX endpoint for teacher search
    [HttpGet]
    public IActionResult SearchTeachers(string term)
    {
        if (string.IsNullOrEmpty(term) || term.Length < 2)
        {
            return Json(new List<object>());
        }
        
        var teachers = db.Teachers
            .Where(t => t.Id.Contains(term) || t.Name.Contains(term))
            .Select(t => new { id = t.Id, name = t.Name })
            .Take(10)
            .ToList();
            
        return Json(teachers);
    }

    // POST: Admin/AddClasses
    [HttpPost]
    public IActionResult AddClasses(CreateClassroomVM model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var classroom = new Classroom
                {
                    GradeCode = model.GradeCode,
                    SubjectId = model.SubjectId,
                    TeacherId = model.TeacherId,
                    Schedule = model.Schedule,
                    status = "Active"
                };

                db.Classrooms.Add(classroom);
                db.SaveChanges();
                
                if (model.SelectedStudentIds != null && model.SelectedStudentIds.Any())
                {
                    foreach (var studentId in model.SelectedStudentIds)
                    {
                        db.ClassroomStudents.Add(new ClassroomStudent
                        {
                            ClassroomId = classroom.ClassroomId,
                            StudentId = studentId
                        });
                    }
                    
                    db.SaveChanges();
                }

                TempData["Success"] = $"Class created successfully for {model.GradeCode}";
                return RedirectToAction("ViewClasses");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error creating class: {ex.Message}");
            }
        }
        
        // If we got this far, something failed, redisplay form
        model.AvailableSubjects = db.Subjects
            .Select(s => new SelectListItem
            {
                Value = s.SubjectId.ToString(),
                Text = $"{s.Name} ({s.SubjectCode})"
            })
            .ToList();

        model.AvailableTeachers = db.Teachers
            .Select(t => new SelectListItem
            {
                Value = t.Id,
                Text = t.Name
            })
            .ToList();
            
        return View(model);
    }
    
    // Subject management
    public IActionResult Subjects()
    {
        var subjects = db.Subjects
            .Select(s => new SubjectVM
            {
                SubjectId = s.SubjectId,
                Name = s.Name,
                SubjectCode = s.SubjectCode,
                Department = s.Department
            })
            .ToList();
            
        return View(subjects);
    }
    
    [HttpPost]
    public IActionResult AddSubject(SubjectVM model)
    {
        if (ModelState.IsValid)
        {
            var subject = new Subject
            {
                Name = model.Name,
                SubjectCode = model.SubjectCode,
                Department = model.Department
            };
            
            db.Subjects.Add(subject);
            db.SaveChanges();
            
            TempData["Success"] = "Subject added successfully";
            return RedirectToAction("Subjects");
        }
        
        return View(model);
    }
}
