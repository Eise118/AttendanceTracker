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
    private readonly Helper hp;
    private readonly IWebHostEnvironment env;

    public AdminController(DB db, Helper hp, IWebHostEnvironment env)
    {
        this.db = db;
        this.hp = hp;
        this.env = env;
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
    // Add these methods for remote validation
    public IActionResult CheckUserId(string id)
    {
        bool available = !db.Users.Any(u => u.Id == id);
        return Json(available);
    }

    public IActionResult CheckUserEmail(string email) 
    { 
        // Only check for duplicate emails in Teachers and Admins, not Students
        bool available = !db.Users.Any(u => u.Email == email && (u.Role == "Teacher" || u.Role == "Admin")); 
        return Json(available); 
    }

    [Authorize(Roles = "Admin")]
    public IActionResult SignUpMenu()
    {
        return View();
    }


    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult SignUpMenu(string role)
    {
        switch (role)
        {
            case "Student":
                return RedirectToAction("SignUpStudent");
            case "Teacher":
                return RedirectToAction("SignUpTeacher");
            case "Admin":
                return RedirectToAction("SignUpAdmin");
            default:
                TempData["Error"] = "Invalid role selection.";
                return RedirectToAction("SignUp");
        }
    }

    [Authorize(Roles = "Admin")]
    public IActionResult SignUpStudent()
    {
        var model = new StudentSignUpVM
        {
            Id = GenerateUserId("Student"),
            Role = "Student",
            EnrollmentDate = DateOnly.FromDateTime(DateTime.Today)
        };
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult SignUpTeacher()
    {
        var model = new TeacherSignUpVM
        {
            Id = GenerateUserId("Teacher"),
            Role = "Teacher"
        };
        return View(model);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult SignUpAdmin()
    {
        var model = new AdminSignUpVM
        {
            Id = GenerateUserId("Admin"),
            Role = "Admin"
        };
        return View(model);
    }

    // Updated SignUp methods that redirects to role-specific signup pages
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult SignUpStudent(StudentSignUpVM vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var student = new Student
                {
                    Id = vm.Id,
                    Name = vm.Name,
                    Email = vm.Email,
                    Hash = hp.HassPassword(vm.Password),
                    Age = vm.Age,
                    Phone = vm.Phone ?? "",
                    Gender = vm.Gender,
                    Role = "Student",
                    Status = "Active",
                    Grade = vm.Grade,
                    Stream = vm.Stream,
                    ParentPhone = vm.ParentPhone,
                    ParentEmail = vm.ParentEmail,
                    EnrollmentDate = vm.EnrollmentDate
                };
                db.Students.Add(student);
                db.SaveChanges();
                TempData["Info"] = "Student registered successfully. Please login.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                // Log the exception details for debugging
                Console.WriteLine($"Error saving student: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }

                ModelState.AddModelError("", $"Error registering student: {ex.Message}");
            }
        }

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult SignUpTeacher(TeacherSignUpVM vm, List<QualificationItem> QualificationItems)
    {
        try
        {
            // Debug information
            Console.WriteLine($"Received form submission with {QualificationItems?.Count ?? 0} qualifications");
            
            // Convert qualification items to a comma-separated string
            if (QualificationItems != null && QualificationItems.Any())
            {
                vm.Qualification = string.Join(", ", QualificationItems
                    .Where(q => !string.IsNullOrWhiteSpace(q.Name))
                    .Select(q => q.ToString()));
                
                Console.WriteLine($"Processed qualifications: {vm.Qualification}");
            }
            
            if (ModelState.IsValid)
            {
                var teacher = new Teacher
                {
                    Id = vm.Id,
                    Name = vm.Name,
                    Email = vm.Email,
                    Hash = hp.HassPassword(vm.Password),
                    Phone = vm.Phone ?? "",
                    Age = vm.Age,
                    Gender = vm.Gender,
                    Role = "Teacher",
                    Status = "Active",
                    Qualification = vm.Qualification,
                    Department = vm.Department
                };
                
                Console.WriteLine($"Creating teacher: {teacher.Id}, {teacher.Name}, {teacher.Email}");
                db.Teachers.Add(teacher);
                db.SaveChanges();
                Console.WriteLine("Teacher saved successfully");
                
                TempData["Success"] = "Teacher registered successfully.";
                return RedirectToAction("Index");
            }
            else
            {
                // Log validation errors
                Console.WriteLine("Model validation failed:");
                foreach (var key in ModelState.Keys)
                {
                    var state = ModelState[key];
                    if (state.Errors.Any())
                    {
                        Console.WriteLine($"- {key}: {string.Join(", ", state.Errors.Select(e => e.ErrorMessage))}");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error saving teacher: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
            }

            ModelState.AddModelError("", $"Error registering teacher: {ex.Message}");
        }

        return View(vm);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult SignUpAdmin(AdminSignUpVM vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var admin = new Admin
                {
                    Id = vm.Id,
                    Name = vm.Name,
                    Email = vm.Email,
                    Hash = hp.HassPassword(vm.Password),
                    Age = vm.Age,
                    Phone = vm.Phone ?? "",
                    Gender = vm.Gender,
                    Role = "Admin",
                    Status = "Active"
                };
                db.Admins.Add(admin);
                db.SaveChanges();
                TempData["Info"] = "Admin registered successfully. Please login.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving admin: {ex.Message}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
                }

                ModelState.AddModelError("", $"Error registering admin: {ex.Message}");
            }
        }

        return View(vm);
    }


    // Get: Admin/ViewClasses
    public IActionResult ViewClasses()
    {
        var classrooms = db.Classrooms
            .Include(c => c.Teacher)
            .Include(c => c.Subject)
            .Include(c => c.ClassSchedules)
            .Select(c => new ClassroomVM
            {
                ClassroomId = c.ClassroomId,
                GradeCode = c.GradeCode,
                SubjectId = c.SubjectId,
                SubjectName = c.Subject.Name,
                TeacherId = c.TeacherId,
                TeacherName = c.Teacher.Name,
                // Updated to use the first schedule or a default if none exists
                ClassTime = c.ClassSchedules.Any() 
                    ? DateTime.Today.Add(c.ClassSchedules.First().StartTime)
                    : DateTime.Today,
                DayOfWeek = c.ClassSchedules.Any() 
                    ? c.ClassSchedules.First().DayOfWeek.ToString() 
                    : "Not Scheduled",
                Status = c.Status,
                Schedules = c.ClassSchedules.Select(s => new ClassScheduleVM
                {
                    Id = s.Id,
                    DayOfWeek = s.DayOfWeek,
                    StartTime = s.StartTime,
                    Duration = s.Duration
                }).ToList()
            })
            .ToList();

        return View(classrooms);
    }

    // GET: Admin/AddClasses
    public IActionResult AddClasses()
    {
        var viewModel = new CreateClassroomVM
        {
            StartDate = DateTime.Now.AddDays(1).Date,
            EndDate = DateTime.Now.AddDays(98).Date, 
            ClassTime = new TimeSpan(9, 0, 0), // Default to 9:00 AM
            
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
                    Status = "Active"
                };

                db.Classrooms.Add(classroom);
                db.SaveChanges();
                
                // Calculate the number of weeks between start and end dates
                int totalWeeks = CalculateWeeksBetween(model.StartDate, model.EndDate);
                
                // Create the weekly schedule for this classroom
                DateTime currentDate = model.StartDate;
                DayOfWeek classDayOfWeek = model.StartDate.DayOfWeek;
                
                for (int week = 0; week < totalWeeks; week++)
                {
                    var classDate = currentDate.AddDays(7 * week);
                    
                    var schedule = new ClassSchedule
                    {
                        ClassroomId = classroom.ClassroomId,
                        DayOfWeek = classDayOfWeek,
                        StartTime = model.ClassTime,
                        Duration = TimeSpan.FromHours(1) // Default duration
                    };
                    
                    db.ClassSchedules.Add(schedule);
                }
                
                // Add students if selected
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
                }
                
                db.SaveChanges();

                TempData["Success"] = $"Class created successfully for {model.GradeCode} with {totalWeeks} weekly sessions";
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

    public string GenerateUserId(string role)
    {
        // Get current year last two digits
        string yearPrefix = DateTime.Now.Year.ToString().Substring(2);
        
        // Define role prefix
        string rolePrefix;
        switch (role.ToLower())
        {
            case "student":
                rolePrefix = "STU";
                break;
            case "teacher":
                rolePrefix = "TCH";
                break;
            case "admin":
                rolePrefix = "ADM";
                break;
            default:
                throw new ArgumentException("Invalid role. Must be Student, Teacher, or Admin", nameof(role));
        }
        
        // Get the highest existing sequence number for this year and role
        string pattern = $"{yearPrefix}{rolePrefix}";
        int lastSequenceNumber = 0;
        
        // Find the last sequence number based on role
        if (role.ToLower() == "student")
        {
            var lastStudent = db.Students
                .Where(u => u.Id.StartsWith(pattern))
                .OrderByDescending(u => u.Id)
                .FirstOrDefault();
                
            if (lastStudent != null)
            {
                // Extract the sequence number (last 5 characters)
                string sequencePart = lastStudent.Id.Substring(pattern.Length);
                int.TryParse(sequencePart, out lastSequenceNumber);
            }
        }
        else if (role.ToLower() == "teacher")
        {
            var lastTeacher = db.Teachers
                .Where(u => u.Id.StartsWith(pattern))
                .OrderByDescending(u => u.Id)
                .FirstOrDefault();
                
            if (lastTeacher != null)
            {
                string sequencePart = lastTeacher.Id.Substring(pattern.Length);
                int.TryParse(sequencePart, out lastSequenceNumber);
            }
        }
        else if (role.ToLower() == "admin")
        {
            var lastAdmin = db.Admins
                .Where(u => u.Id.StartsWith(pattern))
                .OrderByDescending(u => u.Id)
                .FirstOrDefault();
                
            if (lastAdmin != null)
            {
                string sequencePart = lastAdmin.Id.Substring(pattern.Length);
                int.TryParse(sequencePart, out lastSequenceNumber);
            }
        }
        
        int newSequenceNumber = lastSequenceNumber + 1;
        
        // Format the sequence number with leading zeros (5 digits)
        string sequenceNumberFormatted = newSequenceNumber.ToString("D5");
        
        // Combine all parts to create the ID
        string newId = $"{yearPrefix}{rolePrefix}{sequenceNumberFormatted}";
        
        return newId;
    }

    // Helper method calculate the number of weeks
    private int CalculateWeeksBetween(DateTime startDate, DateTime endDate)
    {
        // Ensure end date is not before start date
        if (endDate < startDate)
        {
            return 0;
        }
        
        // Calculate the period between the two dates
        TimeSpan span = endDate - startDate;
        
        // Calculate number of weeks (rounded up)
        int weeks = (int)Math.Ceiling(span.TotalDays / 7);
        
        // Ensure at least 1 week
        return Math.Max(1, weeks);
    }
}
