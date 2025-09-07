//using Demo.Models;
//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.AspNetCore.Mvc.Rendering;
//using Microsoft.EntityFrameworkCore;


//namespace Demo.Controllers;

//[Authorize(Roles = "Admin")]
//public class AdminController : Controller
//{
//    private readonly DB db;
//    private readonly Helper hp;
//    private readonly IWebHostEnvironment env;

//    public AdminController(DB db, Helper hp, IWebHostEnvironment env)
//    {
//        this.db = db;
//        this.hp = hp;
//        this.env = env;
//    }

//    public IActionResult Index()
//    {
//        // Dashboard stats
//        ViewBag.StudentCount = db.Students.Count();
//        ViewBag.TeacherCount = db.Teachers.Count();
//        ViewBag.ClassroomCount = db.Classrooms.Count();
//        ViewBag.SubjectCount = db.Subjects.Count();

//        return View();
//    }
//    // Add these methods for remote validation
//    public IActionResult CheckUserId(string id)
//    {
//        bool available = !db.Users.Any(u => u.Id == id);
//        return Json(available);
//    }

//    public IActionResult CheckUserEmail(string email) 
//    { 
//        // Only check for duplicate emails in Teachers and Admins, not Students
//        bool available = !db.Users.Any(u => u.Email == email && (u.Role == "Teacher" || u.Role == "Admin")); 
//        return Json(available); 
//    }

//    [Authorize(Roles = "Admin")]
//    public IActionResult SignUpMenu()
//    {
//        return View();
//    }

//    public string GenerateUserId(string role)
//    {
//        // Get current year last two digits
//        string yearPrefix = DateTime.Now.Year.ToString().Substring(2);

//        // Define role prefix
//        string rolePrefix;
//        switch (role.ToLower())
//        {
//            case "student":
//                rolePrefix = "STU";
//                break;
//            case "teacher":
//                rolePrefix = "TCH";
//                break;
//            case "admin":
//                rolePrefix = "ADM";
//                break;
//            default:
//                throw new ArgumentException("Invalid role. Must be Student, Teacher, or Admin", nameof(role));
//        }

//        // Get the highest existing sequence number for this year and role
//        string pattern = $"{yearPrefix}{rolePrefix}";
//        int lastSequenceNumber = 0;

//        // Find the last sequence number based on role
//        if (role.ToLower() == "student")
//        {
//            var lastStudent = db.Students
//                .Where(u => u.Id.StartsWith(pattern))
//                .OrderByDescending(u => u.Id)
//                .FirstOrDefault();

//            if (lastStudent != null)
//            {
//                // Extract the sequence number (last 5 characters)
//                string sequencePart = lastStudent.Id.Substring(pattern.Length);
//                int.TryParse(sequencePart, out lastSequenceNumber);
//            }
//        }
//        else if (role.ToLower() == "teacher")
//        {
//            var lastTeacher = db.Teachers
//                .Where(u => u.Id.StartsWith(pattern))
//                .OrderByDescending(u => u.Id)
//                .FirstOrDefault();

//            if (lastTeacher != null)
//            {
//                string sequencePart = lastTeacher.Id.Substring(pattern.Length);
//                int.TryParse(sequencePart, out lastSequenceNumber);
//            }
//        }
//        else if (role.ToLower() == "admin")
//        {
//            var lastAdmin = db.Admins
//                .Where(u => u.Id.StartsWith(pattern))
//                .OrderByDescending(u => u.Id)
//                .FirstOrDefault();

//            if (lastAdmin != null)
//            {
//                string sequencePart = lastAdmin.Id.Substring(pattern.Length);
//                int.TryParse(sequencePart, out lastSequenceNumber);
//            }
//        }

//        int newSequenceNumber = lastSequenceNumber + 1;

//        // Format the sequence number with leading zeros (5 digits)
//        string sequenceNumberFormatted = newSequenceNumber.ToString("D5");

//        // Combine all parts to create the ID
//        string newId = $"{yearPrefix}{rolePrefix}{sequenceNumberFormatted}";

//        return newId;
//    }

//    [HttpPost]
//    [Authorize(Roles = "Admin")]
//    public IActionResult SignUpMenu(string role)
//    {
//        switch (role)
//        {
//            case "Student":
//                return RedirectToAction("SignUpStudent");
//            case "Teacher":
//                return RedirectToAction("SignUpTeacher");
//            case "Admin":
//                return RedirectToAction("SignUpAdmin");
//            default:
//                TempData["Error"] = "Invalid role selection.";
//                return RedirectToAction("SignUp");
//        }
//    }

//    [Authorize(Roles = "Admin")]
//    public IActionResult SignUpStudent()
//    {
//        var model = new StudentSignUpVM
//        {
//            Id = GenerateUserId("Student"),
//            Role = "Student",
//            EnrollmentDate = DateOnly.FromDateTime(DateTime.Today)
//        };
//        return View(model);
//    }

//    [Authorize(Roles = "Admin")]
//    public IActionResult SignUpTeacher()
//    {
//        var model = new TeacherSignUpVM
//        {
//            Id = GenerateUserId("Teacher"),
//            Role = "Teacher"
//        };
//        return View(model);
//    }

//    [Authorize(Roles = "Admin")]
//    public IActionResult SignUpAdmin()
//    {
//        var model = new AdminSignUpVM
//        {
//            Id = GenerateUserId("Admin"),
//            Role = "Admin"
//        };
//        return View(model);
//    }

//    // Updated SignUp methods that redirects to role-specific signup pages
//    [HttpPost]
//    [Authorize(Roles = "Admin")]
//    public IActionResult SignUpStudent(StudentSignUpVM vm)
//    {
//        if (ModelState.IsValid)
//        {
//            try
//            {
//                var student = new Student
//                {
//                    Id = vm.Id,
//                    Name = vm.Name,
//                    Email = vm.Email,
//                    Hash = hp.HassPassword(vm.Password),
//                    Age = vm.Age,
//                    Phone = vm.Phone ?? "",
//                    Gender = vm.Gender,
//                    Role = "Student",
//                    Status = "Active",
//                    Grade = vm.Grade,
//                    Stream = vm.Stream,
//                    ParentPhone = vm.ParentPhone,
//                    ParentEmail = vm.ParentEmail,
//                    EnrollmentDate = vm.EnrollmentDate
//                };
//                db.Students.Add(student);
//                db.SaveChanges();
//                TempData["Info"] = "Student registered successfully. Please login.";
//                return RedirectToAction("Index");
//            }
//            catch (Exception ex)
//            {   // debug purpose
//                Console.WriteLine($"Error saving student: {ex.Message}");
//                if (ex.InnerException != null)
//                {
//                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
//                }

//                ModelState.AddModelError("", $"Error registering student: {ex.Message}");
//            }
//        }

//        return View(vm);
//    }

//    [HttpPost]
//    [Authorize(Roles = "Admin")]
//    public IActionResult SignUpTeacher(TeacherSignUpVM vm, List<QualificationItem> QualificationItems)
//    {
//        try
//        {
//            // Debug information
//            Console.WriteLine($"Received form submission with {QualificationItems?.Count ?? 0} qualifications");

//            // Convert qualification items to a comma-separated string
//            if (QualificationItems != null && QualificationItems.Any())
//            {
//                vm.Qualification = string.Join(", ", QualificationItems
//                    .Where(q => !string.IsNullOrWhiteSpace(q.Name))
//                    .Select(q => q.ToString()));

//                Console.WriteLine($"Processed qualifications: {vm.Qualification}");
//            }

//            if (ModelState.IsValid)
//            {
//                var teacher = new Teacher
//                {
//                    Id = vm.Id,
//                    Name = vm.Name,
//                    Email = vm.Email,
//                    Hash = hp.HassPassword(vm.Password),
//                    Phone = vm.Phone ?? "",
//                    Age = vm.Age,
//                    Gender = vm.Gender,
//                    Role = "Teacher",
//                    Status = "Active",
//                    Qualification = vm.Qualification,
//                    Department = vm.Department
//                };

//                Console.WriteLine($"Creating teacher: {teacher.Id}, {teacher.Name}, {teacher.Email}");
//                db.Teachers.Add(teacher);
//                db.SaveChanges();
//                Console.WriteLine("Teacher saved successfully");

//                TempData["Success"] = "Teacher registered successfully.";
//                return RedirectToAction("Index");
//            }
//            else
//            {
//                // Log validation errors
//                Console.WriteLine("Model validation failed:");
//                foreach (var key in ModelState.Keys)
//                {
//                    var state = ModelState[key];
//                    if (state.Errors.Any())
//                    {
//                        Console.WriteLine($"- {key}: {string.Join(", ", state.Errors.Select(e => e.ErrorMessage))}");
//                    }
//                }
//            }
//        }
//        catch (Exception ex)
//        {
//            Console.WriteLine($"Error saving teacher: {ex.Message}");
//            if (ex.InnerException != null)
//            {
//                Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
//            }

//            ModelState.AddModelError("", $"Error registering teacher: {ex.Message}");
//        }

//        return View(vm);
//    }

//    [HttpPost]
//    [Authorize(Roles = "Admin")]
//    public IActionResult SignUpAdmin(AdminSignUpVM vm)
//    {
//        if (ModelState.IsValid)
//        {
//            try
//            {
//                var admin = new Admin
//                {
//                    Id = vm.Id,
//                    Name = vm.Name,
//                    Email = vm.Email,
//                    Hash = hp.HassPassword(vm.Password),
//                    Age = vm.Age,
//                    Phone = vm.Phone ?? "",
//                    Gender = vm.Gender,
//                    Role = "Admin",
//                    Status = "Active"
//                };
//                db.Admins.Add(admin);
//                db.SaveChanges();
//                TempData["Info"] = "Admin registered successfully. Please login.";
//                return RedirectToAction("Index");
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"Error saving admin: {ex.Message}");
//                if (ex.InnerException != null)
//                {
//                    Console.WriteLine($"Inner exception: {ex.InnerException.Message}");
//                }

//                ModelState.AddModelError("", $"Error registering admin: {ex.Message}");
//            }
//        }

//        return View(vm);
//    }

//    // GET: Admin/AddClasses
//public IActionResult AddClasses()
//{
//    var currentYear = DateTime.Now.Year;
//    var model = new CreateClassroomVM
//    {
//        AcademicYear = currentYear,
//        AvailableYears = Enumerable.Range(currentYear - 1, 5)
//            .Select(year => new SelectListItem
//            {
//                Value = year.ToString(),
//                Text = $"{year}-{year + 1}",
//                Selected = year == currentYear
//            })
//            .ToList()
//    };

//    // Specify the correct view path
//    return View("~/Views/Admin/Classes/AddClasses.cshtml", model);
//}

//// POST: Admin/AddClasses
//[HttpPost]
//public IActionResult AddClasses(CreateClassroomVM model, string[] selectedStudentIds)
//{
//    if (ModelState.IsValid)
//    {
//        try
//        {
//            // Create the classroom record
//            var classroom = new Classroom
//            {
//                GradeCode = model.GradeCode,
//                Status = "Active",
//                Year = new DateOnly(model.AcademicYear, 1, 1) // Use the selected academic year
//            };

//            db.Classrooms.Add(classroom);
//            db.SaveChanges(); // Save first to get the classroom ID

//            // Add students if selected
//            if (selectedStudentIds != null && selectedStudentIds.Any())
//            {
//                foreach (var studentId in selectedStudentIds)
//                {
//                    db.ClassroomStudents.Add(new ClassroomStudent
//                    {
//                        ClassroomId = classroom.Id,
//                        StudentId = studentId
//                    });
//                }

//                db.SaveChanges();
//            }

//            TempData["Success"] = $"Class '{model.GradeCode}' created successfully" + 
//                (selectedStudentIds?.Length > 0 ? $" with {selectedStudentIds.Length} students." : ".");

//            return RedirectToAction("ViewClasses");
//        }
//        catch (Exception ex)
//        {
//            ModelState.AddModelError("", $"Error creating class: {ex.Message}");
//        }
//    }

//    var currentYear = DateTime.Now.Year;
//    model.AvailableYears = Enumerable.Range(currentYear - 1, 5)
//        .Select(year => new SelectListItem
//        {
//            Value = year.ToString(),
//            Text = $"{year}-{year + 1}",
//            Selected = year == model.AcademicYear
//        })
//        .ToList();

//    return View(model);
//}
//    // GET: Admin/ViewClasses
//    public IActionResult ViewClasses()
//    {
//        var classrooms = db.Classrooms
//            .Include(c => c.Students)
//                .ThenInclude(cs => cs.Student)
//            .Select(c => new ClassroomVM
//            {
//                ClassroomId = c.Id,
//                GradeCode = c.GradeCode,
//                AcademicYear = c.Year.Year,
//                Status = c.Status,
//                EnrolledStudents = c.Students.Select(s => new StudentVM
//                {
//                    Id = s.Student.Id,
//                    Name = s.Student.Name,
//                    Email = s.Student.Email,
//                    Grade = s.Student.Grade,
//                    Stream = s.Student.Stream,
//                    EnrollmentDate = s.Student.EnrollmentDate
//                }).ToList(),
//                // Get the schedules from ClassSchedule, not ClassSession directly
//                Schedules = db.ClassSchedules
//                    .Where(cs => cs.ClassroomId == c.Id && cs.Status == "Active")
//                    .Select(cs => new ClassScheduleVM
//                    {
//                        Id = cs.Id,
//                        DayOfWeek = cs.DayOfWeek,
//                        StartTime = cs.StartTime,
//                        EndTime = cs.EndTime,
//                        SubjectName = cs.Subject.Name,
//                        TeacherName = cs.Teacher.Name,
//                        TermName = cs.Term.Name
//                    }).ToList()
//            })
//            .ToList();

//        return View("~/Views/Admin/Classes/ViewClasses.cshtml", classrooms);
//    }

//    // POST: Admin/UpdateClassroom
//    [HttpPost]
//    public IActionResult UpdateClassroom(int classroomId, int academicYear, string status)
//    {
//        try
//        {
//            var classroom = db.Classrooms.Find(classroomId);
//            if (classroom == null)
//            {
//                return NotFound();
//            }

//            // Update properties
//            classroom.Year = new DateOnly(academicYear, 1, 1);
//            classroom.Status = status;

//            db.SaveChanges();

//            TempData["Success"] = "Classroom information updated successfully.";
//            return RedirectToAction("ClassroomDetails", new { id = classroomId });
//        }
//        catch (Exception ex)
//        {
//            TempData["Error"] = $"Error updating classroom: {ex.Message}";
//            return RedirectToAction("ClassroomDetails", new { id = classroomId });
//        }
//    }

//    // GET: Admin/ClassroomDetails/5
//    public IActionResult ClassroomDetails(int id)
//    {
//        var classroom = db.Classrooms
//            .Include(c => c.Students)
//            .ThenInclude(cs => cs.Student)
//            .FirstOrDefault(c => c.Id == id);

//        if (classroom == null)
//        {
//            return NotFound();
//        }

//        // Get class schedules for this classroom
//        var schedules = db.ClassSchedules
//            .Where(cs => cs.ClassroomId == id)
//            .Where(cs => cs.Status == "Active")
//            .Include(cs => cs.Subject)
//            .Include(cs => cs.Teacher)
//            .Include(cs => cs.Term)
//            .ToList();

//        var viewModel = new ClassroomVM
//        {
//            ClassroomId = classroom.Id,
//            GradeCode = classroom.GradeCode,
//            AcademicYear = classroom.Year.Year,
//            Status = classroom.Status,
//            // Map from schedules instead of sessions
//            SubjectId = schedules.FirstOrDefault()?.SubjectId ?? 0,
//            SubjectName = schedules.FirstOrDefault()?.Subject.Name ?? "Not Assigned",
//            TeacherId = schedules.FirstOrDefault()?.TeacherId ?? "Not Assigned",
//            TeacherName = schedules.FirstOrDefault()?.Teacher.Name ?? "Not Assigned",
//            Schedules = schedules.Select(s => new ClassScheduleVM
//            {
//                Id = s.Id,
//                DayOfWeek = s.DayOfWeek,
//                StartTime = s.StartTime,
//                EndTime = s.EndTime,
//                SubjectName = s.Subject.Name,
//                TeacherName = s.Teacher.Name,
//                TermName = s.Term.Name
//            }).ToList(),
//            EnrolledStudents = classroom.Students.Select(s => new StudentVM
//            {
//                Id = s.Student.Id,
//                Name = s.Student.Name,
//                Email = s.Student.Email,
//                Grade = s.Student.Grade,
//                Stream = s.Student.Stream,
//                EnrollmentDate = s.Student.EnrollmentDate
//            }).ToList()
//        };

//        return View("~/Views/Admin/Classes/ClassroomDetails.cshtml", viewModel);
//    }

//    // GET: Admin/AddUniqueClassSession
//    public IActionResult AddUniqueClassSession(int? classroomId = null)
//    {
//        var viewModel = new CreateUniqueClassSessionVM
//        {
//            ClassroomId = classroomId ?? 0,
//            StartTime = new TimeSpan(9, 0, 0), // Default to 9:00 AM
//            EndTime = new TimeSpan(10, 0, 0),  // Default to 10:00 AM

//            AvailableClassrooms = db.Classrooms
//                .Where(c => c.Status == "Active")
//                .Select(c => new SelectListItem
//                {
//                    Value = c.Id.ToString(),
//                    Text = c.GradeCode,
//                    Selected = classroomId.HasValue && c.Id == classroomId.Value
//                })
//                .ToList(),

//            AvailableSubjects = db.Subjects
//                .Select(s => new SelectListItem
//                {
//                    Value = s.SubjectId.ToString(),
//                    Text = $"{s.Name} ({s.SubjectCode})"
//                })
//                .ToList(),

//            AvailableTeachers = db.Teachers
//                .Where(t => t.Status == "Active")
//                .Select(t => new SelectListItem
//                {
//                    Value = t.Id,
//                    Text = t.Name
//                })
//                .ToList()
//        };

//        return View("~/Views/Admin/Classes/AddUniqueClassSession.cshtml", viewModel);
//    }

//    // POST: Admin/AddUniqueClassSession
//    [HttpPost]
//    public IActionResult AddUniqueClassSession(CreateUniqueClassSessionVM model)
//    {
//        if (ModelState.IsValid)
//        {
//            try
//            {
//                // Get the day of week from the session date
//                DayOfWeek sessionDayOfWeek = model.SessionDate.DayOfWeek;

//                // Find or create a default term to use (required by ClassSchedule)
//                var defaultTerm = db.Terms.FirstOrDefault() ?? 
//                                 CreateDefaultTerm();

//                // Create a class schedule for this one-time session
//                var classSchedule = new ClassSchedule
//                {
//                    TermId = defaultTerm.Id,
//                    ClassroomId = model.ClassroomId,
//                    SubjectId = model.SubjectId,
//                    TeacherId = model.TeacherId,
//                    DayOfWeek = sessionDayOfWeek,  // Use day of week from session date
//                    StartTime = model.StartTime,
//                    EndTime = model.EndTime
//                };

//                // Check for scheduling conflicts on the specific date
//                bool hasConflict = CheckSessionConflict(model);
//                if (hasConflict)
//                {
//                    ModelState.AddModelError("", "This class time conflicts with an existing class session on this date.");
//                    PrepareUniqueClassSessionViewModel(model);
//                    return View(model);
//                }

//                // Save the schedule first to get ID
//                db.ClassSchedules.Add(classSchedule);
//                db.SaveChanges();

//                // Create the one-time session linked to the schedule
//                var classSession = new ClassSession
//                {
//                    ClassScheduleId = classSchedule.Id,
//                    SessionDate = DateOnly.FromDateTime(model.SessionDate),
//                    IsCancelled = false,
//                    ClassroomId = model.ClassroomId,
//                    SubjectId = model.SubjectId,
//                    TeacherId = model.TeacherId
//                };

//                db.ClassSessions.Add(classSession);
//                db.SaveChanges();

//                TempData["Success"] = "Special class session created successfully.";
//                return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
//            }
//            catch (Exception ex)
//            {
//                ModelState.AddModelError("", $"Error adding class session: {ex.Message}");
//            }
//        }

//        PrepareUniqueClassSessionViewModel(model);
//        return View("~/Views/Admin/Classes/AddUniqueClassSession.cshtml", model);
//    }

//    // Helper method for the unique class session view model
//    private void PrepareUniqueClassSessionViewModel(CreateUniqueClassSessionVM model)
//    {
//        model.AvailableClassrooms = db.Classrooms
//            .Where(c => c.Status == "Active")
//            .Select(c => new SelectListItem
//            {
//                Value = c.Id.ToString(),
//                Text = c.GradeCode,
//                Selected = c.Id == model.ClassroomId
//            })
//            .ToList();

//        model.AvailableSubjects = db.Subjects
//            .Select(s => new SelectListItem
//            {
//                Value = s.SubjectId.ToString(),
//                Text = $"{s.Name} ({s.SubjectCode})",
//                Selected = s.SubjectId == model.SubjectId
//            })
//            .ToList();

//        model.AvailableTeachers = db.Teachers
//            .Where(t => t.Status == "Active")
//            .Select(t => new SelectListItem
//            {
//                Value = t.Id,
//                Text = t.Name,
//                Selected = t.Id == model.TeacherId
//            })
//            .ToList();
//    }

//    // Helper method to create a default term if none exists
//    private Term CreateDefaultTerm()
//    {
//        var term = new Term
//        {
//            Name = "Default Term",
//            StartDate = DateOnly.FromDateTime(DateTime.Today),
//            EndDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1))
//        };

//        db.Terms.Add(term);
//        db.SaveChanges();
//        return term;
//    }

//    // Helper method to check for session conflicts on a specific date
//    private bool CheckSessionConflict(CreateUniqueClassSessionVM model)
//    {
//        var sessionDate = DateOnly.FromDateTime(model.SessionDate);

//        // Get all sessions on that date
//        var sessionsOnDate = db.ClassSessions
//            .Where(cs => cs.SessionDate == sessionDate)
//            .Include(cs => cs.ClassSchedule)
//            .ToList();

//        // Check teacher conflicts
//        bool teacherConflict = sessionsOnDate.Any(cs => 
//            cs.TeacherId == model.TeacherId &&
//            ((cs.ClassSchedule.StartTime <= model.StartTime && cs.ClassSchedule.EndTime > model.StartTime) ||
//             (cs.ClassSchedule.StartTime < model.EndTime && cs.ClassSchedule.EndTime >= model.EndTime) ||
//             (cs.ClassSchedule.StartTime >= model.StartTime && cs.ClassSchedule.EndTime <= model.EndTime)));

//        // Check classroom conflicts
//        bool classroomConflict = sessionsOnDate.Any(cs => 
//            cs.ClassroomId == model.ClassroomId &&
//            ((cs.ClassSchedule.StartTime <= model.StartTime && cs.ClassSchedule.EndTime > model.StartTime) ||
//             (cs.ClassSchedule.StartTime < model.EndTime && cs.ClassSchedule.EndTime >= model.EndTime) ||
//             (cs.ClassSchedule.StartTime >= model.StartTime && cs.ClassSchedule.EndTime <= model.EndTime)));

//        return teacherConflict || classroomConflict;
//    }

//    // GET: Admin/GetStudentsByGrade
//    [HttpGet]
//    public IActionResult GetStudentsByGrade(int? grade = null, string stream = null, string gradeCode = null, bool usePartialView = false)
//    {
//        try
//        {
//            // Parse grade code if provided instead of separate parameters
//            if (!grade.HasValue && !string.IsNullOrEmpty(gradeCode))
//            {
//                var match = System.Text.RegularExpressions.Regex.Match(gradeCode, @"^(\d+)([A-Za-z]+)$");
//                if (match.Success && match.Groups.Count >= 3)
//                {
//                    if (int.TryParse(match.Groups[1].Value, out var parsedGrade))
//                    {
//                        grade = parsedGrade;
//                        stream = match.Groups[2].Value;
//                    }
//                }
//            }

//            if (!grade.HasValue || string.IsNullOrEmpty(stream))
//            {
//                return usePartialView 
//                    ? PartialView("_StudentList", new List<StudentSelectVM>())
//                    : Json(new { error = "Invalid grade or stream", count = 0, students = Array.Empty<object>() });
//            }

//            var students = db.Students
//                .Where(s => s.Grade == grade.Value && s.Stream == stream && s.Status == "Active")
//                .ToList();

//            if (usePartialView)
//            {
//                var studentVMs = students.Select(s => new StudentSelectVM
//                {
//                    Id = s.Id,
//                    Name = s.Name,
//                    Email = s.Email,
//                    Grade = s.Grade,
//                    Stream = s.Stream,
//                    EnrollmentDate = s.EnrollmentDate,
//                    IsSelected = false
//                }).ToList();

//                return PartialView("_StudentList", studentVMs);
//            }
//            else
//            {
//                // Original JSON response for backward compatibility
//                var studentData = students.Select(s => new 
//                { 
//                    id = s.Id, 
//                    name = s.Name,
//                    email = s.Email,
//                    enrollmentDate = s.EnrollmentDate
//                }).ToList();

//                return Json(new { success = true, count = studentData.Count, students = studentData });
//            }
//        }
//        catch (Exception ex)
//        {
//            return usePartialView 
//                ? PartialView("_StudentList", new List<StudentSelectVM>())
//                : Json(new { error = ex.Message, count = 0, students = Array.Empty<object>() });
//        }
//    }

//    // GET: Admin/SearchTeachers
//    [HttpGet]
//    public IActionResult SearchTeachers(string term)
//    {
//        if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
//        {
//            return Json(Array.Empty<object>());
//        }

//        var teachers = db.Teachers
//            .Where(t => t.Name.Contains(term) || t.Id.Contains(term))
//            .Select(t => new 
//            { 
//                id = t.Id, 
//                name = t.Name 
//            })
//            .Take(10)
//            .ToList();

//        return Json(teachers);
//    }

//    // GET: Admin/ViewTerms
//    public IActionResult ViewTerms()
//    {
//        var terms = db.Terms
//            .Include(t => t.ClassSchedules)
//            .Select(t => new TermVM
//            {
//                Id = t.Id,
//                Name = t.Name,
//                StartDate = t.StartDate.ToDateTime(TimeOnly.MinValue),
//                EndDate = t.EndDate.ToDateTime(TimeOnly.MinValue),
//                ClassScheduleCount = t.ClassSchedules.Count
//            })
//            .ToList();

//        return View(terms);
//    }

//    // GET: Admin/AddTerm
//    public IActionResult AddTerm()
//    {
//        var model = new CreateTermVM
//        {
//            StartDate = DateTime.Today,
//            EndDate = DateTime.Today.AddMonths(6)
//        };
//        return View(model);
//    }

//    // POST: Admin/AddTerm
//    [HttpPost]
//    public IActionResult AddTerm(CreateTermVM model)
//    {
//        if (ModelState.IsValid)
//        {
//            try
//            {
//                var term = new Term
//                {
//                    Name = model.Name,
//                    StartDate = DateOnly.FromDateTime(model.StartDate),
//                    EndDate = DateOnly.FromDateTime(model.EndDate)
//                };

//                db.Terms.Add(term);
//                db.SaveChanges();

//                TempData["Success"] = $"Term '{model.Name}' added successfully.";
//                return RedirectToAction("ViewTerms");
//            }
//            catch (Exception ex)
//            {
//                ModelState.AddModelError("", $"Error adding term: {ex.Message}");
//            }
//        }

//        return View(model);
//    }

//    // GET: Admin/TermDetails/5
//    public IActionResult TermDetails(int id)
//    {
//        var term = db.Terms
//            .Include(t => t.ClassSchedules)
//                .ThenInclude(cs => cs.Classroom)
//            .Include(t => t.ClassSchedules)
//                .ThenInclude(cs => cs.Subject)
//            .Include(t => t.ClassSchedules)
//                .ThenInclude(cs => cs.Teacher)
//            .FirstOrDefault(t => t.Id == id);

//        if (term == null)
//        {
//            return NotFound();
//        }

//        var viewModel = new TermVM
//        {
//            Id = term.Id,
//            Name = term.Name,
//            StartDate = term.StartDate.ToDateTime(TimeOnly.MinValue),
//            EndDate = term.EndDate.ToDateTime(TimeOnly.MinValue),
//            ClassScheduleCount = term.ClassSchedules.Count
//        };

//        return View(viewModel);
//    }

//    // GET: Admin/AddClassSchedule
//    public IActionResult AddClassSchedule(int? termId = null)
//    {
//        var viewModel = new CreateClassScheduleVM
//        {
//            TermId = termId ?? 0,
//            StartTime = new TimeSpan(9, 0, 0), // Default to 9:00 AM
//            EndTime = new TimeSpan(10, 0, 0),  // Default to 10:00 AM

//            AvailableTerms = db.Terms
//                .Select(t => new SelectListItem
//                {
//                    Value = t.Id.ToString(),
//                    Text = t.Name,
//                    Selected = termId.HasValue && t.Id == termId.Value
//                })
//                .ToList(),

//            AvailableClassrooms = db.Classrooms
//                .Where(c => c.Status == "Active")
//                .Select(c => new SelectListItem
//                {
//                    Value = c.Id.ToString(),
//                    Text = c.GradeCode
//                })
//                .ToList(),

//            AvailableSubjects = db.Subjects
//                .Select(s => new SelectListItem
//                {
//                    Value = s.SubjectId.ToString(),
//                    Text = $"{s.Name} ({s.SubjectCode})"
//                })
//                .ToList(),

//            AvailableTeachers = db.Teachers
//                .Where(t => t.Status == "Active")
//                .Select(t => new SelectListItem
//                {
//                    Value = t.Id,
//                    Text = t.Name
//                })
//                .ToList()
//        };

//        return View("~/Views/Admin/Classes/AddClassSchedule.cshtml", viewModel);
//    }

//    // POST: Admin/AddClassSchedule
//    [HttpPost]
//    public IActionResult AddClassSchedule(CreateClassScheduleVM model)
//    {
//        if (ModelState.IsValid)
//        {
//            try
//            {
//                // Get the term for date range
//                var term = db.Terms.Find(model.TermId);
//                if (term == null)
//                {
//                    ModelState.AddModelError("TermId", "Selected term not found.");
//                    PrepareAddClassScheduleViewModel(model);
//                    return View(model);
//                }

//                // Validate schedule duration (must be more than 30 minutes)
//                TimeSpan duration = model.EndTime - model.StartTime;
//                if (duration.TotalMinutes <= 30)
//                {
//                    ModelState.AddModelError("", "Schedule duration must be more than 30 minutes.");
//                    PrepareAddClassScheduleViewModel(model);
//                    return View(model);
//                }

//                // Validate end time (must end by 18:00)
//                if (model.EndTime > new TimeSpan(18, 0, 0))
//                {
//                    ModelState.AddModelError("", "Schedule must end by 6:00 PM (18:00).");
//                    PrepareAddClassScheduleViewModel(model);
//                    return View(model);
//                }

//                // Check for schedule conflicts
//                if (HasScheduleConflict(model.ClassroomId, model.TeacherId, model.DayOfWeek, 
//                    model.StartTime, model.EndTime))
//                {
//                    ModelState.AddModelError("", "There is a scheduling conflict. This time slot is already booked.");
//                    PrepareAddClassScheduleViewModel(model);
//                    return View(model);
//                }

//                // Create the class schedule record
//                var classSchedule = new ClassSchedule
//                {
//                    TermId = model.TermId,
//                    ClassroomId = model.ClassroomId,
//                    SubjectId = model.SubjectId,
//                    TeacherId = model.TeacherId,
//                    DayOfWeek = model.DayOfWeek,
//                    StartTime = model.StartTime,
//                    EndTime = model.EndTime,
//                    Status = "Active" // Set the initial status to Active
//                };

//                db.ClassSchedules.Add(classSchedule);
//                db.SaveChanges();

//                // Generate class sessions if requested
//                if (model.GenerateSessions)
//                {
//                    // Find all dates of the selected day of week within the term
//                    var sessions = GetDatesOfDayInRange(
//                        model.DayOfWeek, 
//                        term.StartDate.ToDateTime(TimeOnly.MinValue), 
//                        term.EndDate.ToDateTime(TimeOnly.MinValue));

//                    foreach (var date in sessions)
//                    {
//                        var session = new ClassSession
//                        {
//                            ClassScheduleId = classSchedule.Id,
//                            SessionDate = DateOnly.FromDateTime(date),
//                            IsCancelled = false,
//                            ClassroomId = model.ClassroomId,
//                            SubjectId = model.SubjectId,
//                            TeacherId = model.TeacherId
//                        };

//                        db.ClassSessions.Add(session);
//                    }

//                    db.SaveChanges();
//                    TempData["Success"] = $"Class schedule and {sessions.Count} class sessions created successfully.";
//                }
//                else
//                {
//                    TempData["Success"] = "Class schedule created successfully.";
//                }

//                return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
//            }
//            catch (Exception ex)
//            {
//                ModelState.AddModelError("", $"Error creating class schedule: {ex.Message}");
//            }
//        }

//        PrepareAddClassScheduleViewModel(model);
//        return View("~/Views/Admin/Classes/AddClassSchedule.cshtml", model);
//    }

//    private void PrepareAddClassScheduleViewModel(CreateClassScheduleVM model)
//    {
//        model.AvailableTerms = db.Terms
//            .Select(t => new SelectListItem
//            {
//                Value = t.Id.ToString(),
//                Text = t.Name,
//                Selected = t.Id == model.TermId
//            })
//            .ToList();

//        model.AvailableClassrooms = db.Classrooms
//            .Where(c => c.Status == "Active")
//            .Select(c => new SelectListItem
//            {
//                Value = c.Id.ToString(),
//                Text = c.GradeCode,
//                Selected = c.Id == model.ClassroomId
//            })
//            .ToList();

//        model.AvailableSubjects = db.Subjects
//            .Select(s => new SelectListItem
//            {
//                Value = s.SubjectId.ToString(),
//                Text = $"{s.Name} ({s.SubjectCode})",
//                Selected = s.SubjectId == model.SubjectId
//            })
//            .ToList();

//        model.AvailableTeachers = db.Teachers
//            .Where(t => t.Status == "Active")
//            .Select(t => new SelectListItem
//            {
//                Value = t.Id,
//                Text = t.Name,
//                Selected = t.Id == model.TeacherId
//            })
//            .ToList();
//    }

//    private bool HasScheduleConflict(int classroomId, string teacherId, DayOfWeek dayOfWeek,
//    TimeSpan startTime, TimeSpan endTime, int? currentScheduleId = null)
//    {
//        // Start with all active schedules for the same day of week
//        var query = db.ClassSchedules
//            .Where(cs => cs.DayOfWeek == dayOfWeek && cs.Status == "Active");

//        // Exclude the current schedule if we're editing
//        if (currentScheduleId.HasValue)
//        {
//            query = query.Where(cs => cs.Id != currentScheduleId.Value);
//        }

//        // Check for classroom conflicts
//        bool classroomConflict = query
//            .Where(cs => cs.ClassroomId == classroomId)
//            .Any(cs =>
//                (cs.StartTime <= startTime && cs.EndTime > startTime) ||
//                (cs.StartTime < endTime && cs.EndTime >= endTime) ||
//                (cs.StartTime >= startTime && cs.EndTime <= endTime));

//        // Check for teacher conflicts
//        bool teacherConflict = query
//            .Where(cs => cs.TeacherId == teacherId)
//            .Any(cs =>
//                (cs.StartTime <= startTime && cs.EndTime > startTime) ||
//                (cs.StartTime < endTime && cs.EndTime >= endTime) ||
//                (cs.StartTime >= startTime && cs.EndTime <= endTime));

//        return classroomConflict || teacherConflict;
//    }
//    private List<DateTime> GetDatesOfDayInRange(DayOfWeek targetDayOfWeek, DateTime startDate, DateTime endDate)
//    {
//        var result = new List<DateTime>();

//        // Find the first occurrence of the target day of week
//        var currentDate = startDate;
//        while (currentDate.DayOfWeek != targetDayOfWeek)
//        {
//            currentDate = currentDate.AddDays(1);
//            if (currentDate > endDate) return result; // No occurrences in the range
//        }

//        // Add all occurrences of the target day
//        while (currentDate <= endDate)
//        {
//            result.Add(currentDate);
//            currentDate = currentDate.AddDays(7); // Jump to next week
//        }

//        return result;
//    }

//    // POST: Admin/AddStudentsToClassroom
//    //[HttpPost]
//    //public IActionResult AddStudentsToClassroom(int classroomId, string[] studentIds)
//    //{
//    //    if (studentIds == null || !studentIds.Any())
//    //    {
//    //        return Json(new { success = false, message = "No students selected" });
//    //    }

//    //    try
//    //    {
//    //        // Get the classroom
//    //        var classroom = db.Classrooms.Find(classroomId);
//    //        if (classroom == null)
//    //        {
//    //            return Json(new { success = false, message = "Classroom not found" });
//    //        }

//    //        // Get existing classroom students to avoid duplicates
//    //        var existingStudentIds = db.ClassroomStudents
//    //            .Where(cs => cs.ClassroomId == classroomId)
//    //            .Select(cs => cs.StudentId)
//    //            .ToList();

//    //        // Only add students that aren't already in the classroom
//    //        var newStudentIds = studentIds.Where(id => !existingStudentIds.Contains(id)).ToList();

//    //        // Add new students to classroom
//    //        foreach (var studentId in newStudentIds)
//    //        {
//    //            db.ClassroomStudents.Add(new ClassroomStudent
//    //            {
//    //                ClassroomId = classroomId,
//    //                StudentId = studentId
//    //            });
//    //        }

//    //        db.SaveChanges();

//    //        return Json(new 
//    //        { 
//    //            success = true, 
//    //            message = $"{newStudentIds.Count} students added to classroom {classroom.GradeCode}",
//    //            totalStudents = existingStudentIds.Count + newStudentIds.Count
//    //        });
//    //    }
//    //    catch (Exception ex)
//    //    {
//    //        return Json(new { success = false, message = $"Error: {ex.Message}" });
//    //    }
//    //}

//    // GET: Admin/AddStudentsToClass/
//    // GET: Admin/AddStudentsToClass/
//    public IActionResult AddStudentsToClass(int id)
//    {
//        // Get the classroom
//        var classroom = db.Classrooms
//            .Include(c => c.Students)
//                .ThenInclude(cs => cs.Student)
//            .FirstOrDefault(c => c.Id == id);

//        if (classroom == null)
//        {
//            return NotFound();
//        }

//        // Get all student IDs that are enrolled in ANY classroom
//        var allEnrolledStudentIds = db.ClassroomStudents
//            .Select(cs => cs.StudentId)
//            .Distinct()
//            .ToList();

//        // Get all available students (excluding those already enrolled in ANY classroom)
//        var availableStudents = db.Students
//            .Where(s => s.Status == "Active" && !allEnrolledStudentIds.Contains(s.Id))
//            .Select(s => new StudentSelectVM
//            {
//                Id = s.Id,
//                Name = s.Name,
//                Email = s.Email,
//                Grade = s.Grade,
//                Stream = s.Stream,
//                EnrollmentDate = s.EnrollmentDate,
//                IsSelected = false
//            })
//            .ToList();

//        // Get list of unique grades and streams for filtering
//        var availableGrades = db.Students
//            .Where(s => s.Status == "Active")
//            .Select(s => s.Grade)
//            .Distinct()
//            .OrderBy(g => g)
//            .ToList();

//        var availableStreams = db.Students
//            .Where(s => s.Status == "Active")
//            .Select(s => s.Stream)
//            .Distinct()
//            .OrderBy(s => s)
//            .ToList();

//        var viewModel = new AddStudentsToClassroomVM
//        {
//            ClassroomId = classroom.Id,
//            GradeCode = classroom.GradeCode,
//            AcademicYear = classroom.Year.Year,
//            CurrentStudentsCount = classroom.Students.Count,
//            AvailableStudents = availableStudents,
//            AvailableGrades = availableGrades,
//            AvailableStreams = availableStreams
//        };

//        return View("~/Views/Admin/Classes/AddStudentsToClass.cshtml", viewModel);
//    }

//    // POST: Admin/AddStudentsToClass
//    [HttpPost]
//    public IActionResult AddStudentsToClass(AddStudentsToClassroomVM model)
//    {
//        // Validate classroom ID
//        var classroom = db.Classrooms.Find(model.ClassroomId);
//        if (classroom == null)
//        {
//            TempData["Error"] = "Classroom not found.";
//            return RedirectToAction("ViewClasses");
//        }

//        // If no students selected, show message but don't treat as error
//        if (model.SelectedStudentIds == null || !model.SelectedStudentIds.Any())
//        {
//            TempData["Info"] = "No students were selected to add.";
//            return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
//        }

//        try
//        {
//            // Get existing classroom students to avoid duplicates
//            var existingStudentIds = db.ClassroomStudents
//                .Where(cs => cs.ClassroomId == model.ClassroomId)
//                .Select(cs => cs.StudentId)
//                .ToList();

//            // Only add students that aren't already in the classroom
//            var newStudentIds = model.SelectedStudentIds
//                .Where(id => !existingStudentIds.Contains(id))
//                .ToList();

//            // Add new students to classroom
//            foreach (var studentId in newStudentIds)
//            {
//                db.ClassroomStudents.Add(new ClassroomStudent
//                {
//                    ClassroomId = model.ClassroomId,
//                    StudentId = studentId
//                });
//            }

//            db.SaveChanges();

//            TempData["Success"] = $"{newStudentIds.Count} students added to classroom {classroom.GradeCode}.";
//            // Use RedirectToAction instead of returning the view directly
//            return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
//        }
//        catch (Exception ex)
//        {
//            TempData["Error"] = $"Error adding students: {ex.Message}";
//            return RedirectToAction("AddStudentsToClass", new { id = model.ClassroomId });
//        }
//    }

//    // GET: Admin/FilterStudents
//    [HttpGet]
//    public IActionResult FilterStudents(int classroomId, int? grade = null, string stream = null, string search = null)
//    {
//        try
//        {
//            // Get ALL enrolled student IDs from any classroom
//            var allEnrolledStudentIds = db.ClassroomStudents
//                .Select(cs => cs.StudentId)
//                .Distinct()
//                .ToList();

//            // Base query - active students not in ANY classroom
//            var query = db.Students.Where(s => s.Status == "Active" && !allEnrolledStudentIds.Contains(s.Id));

//            // Apply filters if provided
//            if (grade.HasValue)
//            {
//                query = query.Where(s => s.Grade == grade.Value);
//            }

//            if (!string.IsNullOrEmpty(stream))
//            {
//                query = query.Where(s => s.Stream == stream);
//            }

//            if (!string.IsNullOrEmpty(search))
//            {
//                query = query.Where(s => s.Name.Contains(search) || s.Id.Contains(search) || s.Email.Contains(search));
//            }

//            // Get filtered students
//            var students = query
//                .Select(s => new StudentSelectVM
//                {
//                    Id = s.Id,
//                    Name = s.Name,
//                    Email = s.Email,
//                    Grade = s.Grade,
//                    Stream = s.Stream,
//                    EnrollmentDate = s.EnrollmentDate,
//                    IsSelected = false
//                })
//                .ToList();

//            return PartialView("_StudentList", students);
//        }
//        catch (Exception ex)
//        {
//            // Return error in partial view
//            return PartialView("_ErrorPartial", $"Error filtering students: {ex.Message}");
//        }
//    }

//    // GET: Admin/EditClassSchedule/5
//    public IActionResult EditClassSchedule(int id)
//    {
//        var schedule = db.ClassSchedules
//            .Include(cs => cs.Subject)
//            .Include(cs => cs.Teacher)
//            .Include(cs => cs.Term)
//            .Include(cs => cs.Classroom)
//            .FirstOrDefault(cs => cs.Id == id);

//        if (schedule == null)
//        {
//            return NotFound();
//        }

//        var viewModel = new EditClassScheduleVM
//        {
//            Id = schedule.Id,
//            TermId = schedule.TermId,
//            ClassroomId = schedule.ClassroomId,
//            SubjectId = schedule.SubjectId,
//            TeacherId = schedule.TeacherId,
//            DayOfWeek = schedule.DayOfWeek,
//            StartTime = schedule.StartTime,
//            EndTime = schedule.EndTime,
//            ClassroomName = schedule.Classroom.GradeCode,
//            Status = schedule.Status,

//            AvailableTerms = db.Terms
//                .Select(t => new SelectListItem
//                {
//                    Value = t.Id.ToString(),
//                    Text = t.Name,
//                    Selected = t.Id == schedule.TermId
//                })
//                .ToList(),

//            AvailableSubjects = db.Subjects
//                .Select(s => new SelectListItem
//                {
//                    Value = s.SubjectId.ToString(),
//                    Text = $"{s.Name} ({s.SubjectCode})",
//                    Selected = s.SubjectId == schedule.SubjectId
//                })
//                .ToList(),

//            AvailableTeachers = db.Teachers
//                .Where(t => t.Status == "Active")
//                .Select(t => new SelectListItem
//                {
//                    Value = t.Id,
//                    Text = t.Name,
//                    Selected = t.Id == schedule.TeacherId
//                })
//                .ToList()
//        };

//        return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", viewModel);
//    }

//    // POST: Admin/EditClassSchedule/5
//    [HttpPost]
//    public IActionResult EditClassSchedule(EditClassScheduleVM model)
//    {
//        if (ModelState.IsValid)
//        {
//            try
//            {
//                var schedule = db.ClassSchedules.Find(model.Id);
//                if (schedule == null)
//                {
//                    return NotFound();
//                }

//                // Validate schedule duration (must be more than 30 minutes)
//                TimeSpan duration = model.EndTime - model.StartTime;
//                if (duration.TotalMinutes <= 30)
//                {
//                    ModelState.AddModelError("", "Schedule duration must be more than 30 minutes.");
//                    PrepareEditClassScheduleViewModel(model);
//                    return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
//                }

//                // Validate end time (must end by 18:00)
//                if (model.EndTime > new TimeSpan(18, 0, 0))
//                {
//                    ModelState.AddModelError("", "Schedule must end by 6:00 PM (18:00).");
//                    PrepareEditClassScheduleViewModel(model);
//                    return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
//                }

//                // Check for schedule conflicts
//                if (HasScheduleConflict(model.ClassroomId, model.TeacherId, model.DayOfWeek, 
//                    model.StartTime, model.EndTime, model.Id))
//                {
//                    ModelState.AddModelError("", "There is a scheduling conflict. This time slot is already booked.");
//                    PrepareEditClassScheduleViewModel(model);
//                    return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
//                }

//                // Update schedule properties
//                schedule.TermId = model.TermId;
//                schedule.SubjectId = model.SubjectId;
//                schedule.TeacherId = model.TeacherId;
//                schedule.DayOfWeek = model.DayOfWeek;
//                schedule.StartTime = model.StartTime;
//                schedule.EndTime = model.EndTime;

//                db.SaveChanges();

//                // Update associated class sessions if needed
//                if (model.UpdateSessions)
//                {
//                    var sessions = db.ClassSessions
//                        .Where(cs => cs.ClassScheduleId == model.Id && !cs.IsCancelled)
//                        .ToList();

//                    foreach (var session in sessions)
//                    {
//                        session.SubjectId = model.SubjectId;
//                        session.TeacherId = model.TeacherId;
//                    }

//                    db.SaveChanges();
//                }

//                TempData["Success"] = "Class schedule updated successfully.";
//                return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
//            }
//            catch (Exception ex)
//            {
//                ModelState.AddModelError("", $"Error updating class schedule: {ex.Message}");
//            }
//        }

//        PrepareEditClassScheduleViewModel(model);
//        return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
//    }

//    // Helper method to prepare edit view model
//    private void PrepareEditClassScheduleViewModel(EditClassScheduleVM model)
//    {
//        model.AvailableTerms = db.Terms
//            .Select(t => new SelectListItem
//            {
//                Value = t.Id.ToString(),
//                Text = t.Name,
//                Selected = t.Id == model.TermId
//            })
//            .ToList();

//        model.AvailableSubjects = db.Subjects
//            .Select(s => new SelectListItem
//            {
//                Value = s.SubjectId.ToString(),
//                Text = $"{s.Name} ({s.SubjectCode})",
//                Selected = s.SubjectId == model.SubjectId
//            })
//            .ToList();

//        model.AvailableTeachers = db.Teachers
//            .Where(t => t.Status == "Active")
//            .Select(t => new SelectListItem
//            {
//                Value = t.Id,
//                Text = t.Name,
//                Selected = t.Id == model.TeacherId
//            })
//            .ToList();
//    }

//    // POST: Admin/DeleteClassSchedule
//    [HttpPost]
//    public IActionResult DeleteClassSchedule(int id, int classroomId, string cancellationReason)
//    {
//        try
//        {
//            var schedule = db.ClassSchedules
//                .Include(cs => cs.ClassSessions)
//                .FirstOrDefault(cs => cs.Id == id);

//            if (schedule == null)
//            {
//                return NotFound();
//            }

//            // Format the cancellation reason
//            var reason = string.IsNullOrWhiteSpace(cancellationReason) 
//                ? "Schedule removed by administrator" 
//                : cancellationReason.Trim();

//            // Mark all associated class sessions as cancelled
//            foreach (var session in schedule.ClassSessions.ToList())
//            {
//                // Mark as cancelled
//                session.IsCancelled = true;
//                session.CancellationReason = reason;
//            }

//            // Mark the schedule as inactive (soft delete) instead of removing it
//            schedule.Status = "Inactive";

//            // Save changes
//            db.SaveChanges();

//            TempData["Success"] = "Class schedule deactivated successfully. All associated sessions have been marked as cancelled.";
//            return RedirectToAction("ClassroomDetails", new { id = classroomId });
//        }
//        catch (Exception ex)
//        {
//            TempData["Error"] = $"Error deactivating class schedule: {ex.Message}";
//            return RedirectToAction("ClassroomDetails", new { id = classroomId });
//        }
//    }
//}

using Demo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using X.PagedList;
using X.PagedList.Extensions;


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

    //=============================================================================
    // DASHBOARD & GENERAL
    //=============================================================================

    public IActionResult Index()
    {
        // Dashboard stats
        ViewBag.StudentCount = db.Students.Count();
        ViewBag.TeacherCount = db.Teachers.Count();
        ViewBag.ClassroomCount = db.Classrooms.Count();
        ViewBag.SubjectCount = db.Subjects.Count();

        return View();
    }

    //=============================================================================
    // USER MANAGEMENT
    //=============================================================================

    // VALIDATION METHODS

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

    // USER ID GENERATION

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

    //// USER REGISTRATION - GET METHODS

    //[Authorize(Roles = "Admin")]
    //public IActionResult ManageUserMenu()
    //{
    //    return View("~/Views/Admin/User/ManageUserMenu.cshtml");
    //}

    [Authorize(Roles = "Admin")]
    public IActionResult SignUpStudent()
    {
        var model = new StudentSignUpVM
        {
            Id = GenerateUserId("Student"),
            Role = "Student",
            EnrollmentDate = DateOnly.FromDateTime(DateTime.Today)
        };
        return View("~/Views/Admin/User/SignUpStudent.cshtml", model);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult SignUpTeacher()
    {
        var model = new TeacherSignUpVM
        {
            Id = GenerateUserId("Teacher"),
            Role = "Teacher"
        };
        return View("~/Views/Admin/User/SignUpTeacher.cshtml", model);
    }

    [Authorize(Roles = "Admin")]
    public IActionResult SignUpAdmin()
    {
        var model = new AdminSignUpVM
        {
            Id = GenerateUserId("Admin"),
            Role = "Admin"
        };
        return View("~/Views/Admin/User/SignUpAdmin.cshtml", model);
    }


    // GET: Admin/ManageUsers
    [Authorize(Roles = "Admin")]
    public IActionResult ManageUsers()
    {
        // Get available terms and classrooms for filtering
        ViewBag.Terms = db.Terms
            .OrderByDescending(t => t.StartDate)
            .ToList();

        ViewBag.Classrooms = db.Classrooms
            .Where(c => c.Status == "Active")
            .ToList();

        var model = new UserManagementVM
        {
            AdminCount = db.Admins.Count(),
            TeacherCount = db.Teachers.Count(),
            StudentCount = db.Students.Count()
        };

        return View("~/Views/Admin/User/ManageUsers.cshtml", model);
    }

    // Enhanced GetUsersList method with filtering capabilities
    [HttpGet]
    public IActionResult GetUsersList(string role, string termId = null, string classroomId = null, string department = null)
    {
        try
        {
            List<UserSummaryVM> users = new();

            switch (role.ToLower())
            {
                case "admin":
                    users = db.Admins.Select(a => new UserSummaryVM
                    {
                        Id = a.Id,
                        Name = a.Name,
                        Email = a.Email,
                        Role = a.Role,
                        Status = a.Status,
                        Age = a.Age
                    }).ToList();
                    break;

                case "teacher":
                    var teacherQuery = db.Teachers.AsQueryable();

                    // Apply department filter if specified
                    if (!string.IsNullOrEmpty(department))
                    {
                        teacherQuery = teacherQuery.Where(t => t.Department == department);
                    }

                    users = teacherQuery.Select(t => new UserSummaryVM
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Email = t.Email,
                        Role = t.Role,
                        Status = t.Status,
                        Age = t.Age,
                        Department = t.Department,
                        Qualifications = t.Qualification
                    }).ToList();
                    break;

                case "student":
                    var studentQuery = db.Students.AsQueryable();

                    // Apply classroom filter if specified
                    if (!string.IsNullOrEmpty(classroomId) && int.TryParse(classroomId, out int classId))
                    {
                        // Get students in the specified classroom
                        var studentIds = db.ClassroomStudents
                            .Where(cs => cs.ClassroomId == classId)
                            .Select(cs => cs.StudentId)
                            .ToList();

                        studentQuery = studentQuery.Where(s => studentIds.Contains(s.Id));
                    }

                    // Apply term filter if specified
                    if (!string.IsNullOrEmpty(termId) && int.TryParse(termId, out int tId))
                    {
                        // Get the term
                        var term = db.Terms.Find(tId);
                        if (term != null)
                        {
                            // Find classes in this term
                            var classIdsInTerm = db.ClassSchedules
                                .Where(cs => cs.TermId == tId)
                                .Select(cs => cs.ClassroomId)
                                .Distinct()
                                .ToList();

                            // Get all students in these classrooms
                            var studentIdsInTerm = db.ClassroomStudents
                                .Where(cs => classIdsInTerm.Contains(cs.ClassroomId))
                                .Select(cs => cs.StudentId)
                                .ToList();

                            studentQuery = studentQuery.Where(s => studentIdsInTerm.Contains(s.Id));
                        }
                    }

                    users = studentQuery.Select(s => new UserSummaryVM
                    {
                        Id = s.Id,
                        Name = s.Name,
                        Email = s.Email,
                        Role = s.Role,
                        Status = s.Status,
                        Age = s.Age,
                        Grade = s.Grade,
                        Stream = s.Stream
                    }).ToList();
                    break;

                default:
                    return BadRequest("Invalid role specified");
            }

            return Json(users);
        }
        catch (Exception ex)
        {
            return Json(new { error = ex.Message });
        }
    }

    // Get user counts for dashboard
    [HttpGet]
    public IActionResult GetUserCounts()
    {
        try
        {
            return Json(new
            {
                adminCount = db.Admins.Count(),
                teacherCount = db.Teachers.Count(),
                studentCount = db.Students.Count()
            });
        }
        catch (Exception)
        {
            return Json(new
            {
                adminCount = 0,
                teacherCount = 0,
                studentCount = 0,
                error = "Error retrieving user counts"
            });
        }
    }

    [Authorize(Roles = "Admin")]
    public IActionResult UserList(string role)
    {
        var viewModel = new UserListViewModel
        {
            Role = role,
            RoleTitle = role switch
            {
                "student" => "Student Management",
                "teacher" => "Teacher Management",
                "admin" => "Administrator Management",
                _ => "User Management"
            }
        };

        // Load filter options based on role
        switch (role.ToLower())
        {
            case "student":
                // Get terms for filtering
                viewModel.Terms = db.Terms
                    .OrderByDescending(t => t.StartDate)
                    .ToList();

                // Get classrooms for filtering
                viewModel.Classrooms = db.Classrooms
                    .Where(c => c.Status == "Active")
                    .OrderBy(c => c.GradeCode)
                    .ToList();
                break;

            case "teacher":
                // Get departments for filtering
                viewModel.Departments = db.Teachers
                    .Where(t => !string.IsNullOrEmpty(t.Department))
                    .Select(t => t.Department)
                    .Distinct()
                    .OrderBy(d => d)
                    .ToList();
                break;
        }

        return View("~/Views/Admin/User/UserList.cshtml", viewModel);
    }

    // Get details for a specific user
    [HttpGet]
    public IActionResult UserDetails(string id, string role)
    {
        try
        {
            UserDetailsVM userDetails;

            switch (role.ToLower())
            {
                case "admin":
                    var admin = db.Admins.FirstOrDefault(a => a.Id == id);
                    if (admin == null)
                        return NotFound();

                    userDetails = new UserDetailsVM
                    {
                        Id = admin.Id,
                        Name = admin.Name,
                        Email = admin.Email,
                        Role = admin.Role,
                        Status = admin.Status,
                        Age = admin.Age,
                        Phone = admin.Phone,
                        Gender = admin.Gender,
                        PhotoPath = admin.PhotoPath
                    };
                    return View("~/Views/Admin/User/UserDetails.cshtml", userDetails);

                case "teacher":
                    var teacher = db.Teachers.FirstOrDefault(t => t.Id == id);
                    if (teacher == null)
                        return NotFound();

                    userDetails = new UserDetailsVM
                    {
                        Id = teacher.Id,
                        Name = teacher.Name,
                        Email = teacher.Email,
                        Role = teacher.Role,
                        Status = teacher.Status,
                        Age = teacher.Age,
                        Phone = teacher.Phone,
                        Gender = teacher.Gender,
                        PhotoPath = teacher.PhotoPath,
                        Department = teacher.Department,
                        Qualifications = teacher.Qualification
                    };
                    return View("~/Views/Admin/User/UserDetails.cshtml", userDetails);

                case "student":
                    var student = db.Students.FirstOrDefault(s => s.Id == id);
                    if (student == null)
                        return NotFound();

                    // Get the student's classroom if any
                    var classroom = db.ClassroomStudents
                        .Where(cs => cs.StudentId == id)
                        .Select(cs => cs.Classroom.GradeCode)
                        .FirstOrDefault();

                    userDetails = new UserDetailsVM
                    {
                        Id = student.Id,
                        Name = student.Name,
                        Email = student.Email,
                        Role = student.Role,
                        Status = student.Status,
                        Age = student.Age,
                        Phone = student.Phone,
                        Gender = student.Gender,
                        PhotoPath = student.PhotoPath,
                        Grade = student.Grade,
                        Stream = student.Stream,
                        EnrollmentDate = student.EnrollmentDate,
                        ParentPhone = student.ParentPhone,
                        ParentEmail = student.ParentEmail,
                        ClassroomCode = classroom
                    };
                    return View("~/Views/Admin/User/UserDetails.cshtml", userDetails);

                default:
                    return BadRequest("Invalid role specified");
            }
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error retrieving user details: {ex.Message}";
            return RedirectToAction("ManageUsers");
        }
    }

    // Get user for editing
    [HttpGet]
    public IActionResult EditUser(string id, string role)
    {
        try
        {
            EditUserVM model;

            switch (role.ToLower())
            {
                case "admin":
                    var admin = db.Admins.FirstOrDefault(a => a.Id == id);
                    if (admin == null)
                        return NotFound();

                    model = new EditUserVM
                    {
                        Id = admin.Id,
                        Name = admin.Name,
                        Email = admin.Email,
                        Role = admin.Role,
                        Status = admin.Status,
                        Age = admin.Age,
                        Phone = admin.Phone,
                        Gender = admin.Gender
                    };
                    break;

                case "teacher":
                    var teacher = db.Teachers.FirstOrDefault(t => t.Id == id);
                    if (teacher == null)
                        return NotFound();

                    model = new EditUserVM
                    {
                        Id = teacher.Id,
                        Name = teacher.Name,
                        Email = teacher.Email,
                        Role = teacher.Role,
                        Status = teacher.Status,
                        Age = teacher.Age,
                        Phone = teacher.Phone,
                        Gender = teacher.Gender,
                        Department = teacher.Department,
                        Qualifications = teacher.Qualification
                    };
                    break;

                case "student":
                    var student = db.Students.FirstOrDefault(s => s.Id == id);
                    if (student == null)
                        return NotFound();

                    model = new EditUserVM
                    {
                        Id = student.Id,
                        Name = student.Name,
                        Email = student.Email,
                        Role = student.Role,
                        Status = student.Status,
                        Age = student.Age,
                        Phone = student.Phone,
                        Gender = student.Gender,
                        Grade = student.Grade != 0 ? student.Grade : 7,
                        Stream = student.Stream ?? "A",
                        EnrollmentDate = student.EnrollmentDate != default ? student.EnrollmentDate : DateOnly.FromDateTime(DateTime.Today),
                        ParentPhone = student.ParentPhone ?? "",
                        ParentEmail = student.ParentEmail ?? ""
                    };
                    break;

                default:
                    return BadRequest("Invalid role specified");
            }

            return View("~/Views/Admin/User/EditUser.cshtml", model);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error retrieving user for editing: {ex.Message}";
            return RedirectToAction("ManageUsers");
        }
    }

    // Save edited user
    [HttpPost]
    public IActionResult EditUser(EditUserVM model)
    {
        if (!ModelState.IsValid)
        {
            return View("~/Views/Admin/User/EditUser.cshtml", model);
        }

        try
        {
            switch (model.Role.ToLower())
            {
                case "admin":
                    var admin = db.Admins.FirstOrDefault(a => a.Id == model.Id);
                    if (admin == null)
                        return NotFound();

                    admin.Name = model.Name;
                    admin.Email = model.Email;
                    admin.Age = model.Age;
                    admin.Phone = model.Phone;
                    admin.Gender = model.Gender;
                    admin.Status = model.Status;

                    // Process photo if uploaded
                    if (model.Photo != null)
                    {
                        string uniqueFileName = ProcessUploadedPhoto(model.Photo, "admins");
                        admin.PhotoPath = uniqueFileName;
                    }

                    db.SaveChanges();
                    break;

                case "teacher":
                    var teacher = db.Teachers.FirstOrDefault(t => t.Id == model.Id);
                    if (teacher == null)
                        return NotFound();

                    teacher.Name = model.Name;
                    teacher.Email = model.Email;
                    teacher.Age = model.Age;
                    teacher.Phone = model.Phone;
                    teacher.Gender = model.Gender;
                    teacher.Status = model.Status;
                    teacher.Department = model.Department;
                    teacher.Qualification = model.Qualifications;

                    // Process photo if uploaded
                    if (model.Photo != null)
                    {
                        string uniqueFileName = ProcessUploadedPhoto(model.Photo, "teachers");
                        teacher.PhotoPath = uniqueFileName;
                    }

                    db.SaveChanges();
                    break;

                case "student":
                    var student = db.Students.FirstOrDefault(s => s.Id == model.Id);
                    if (student == null)
                        return NotFound();

                    student.Name = model.Name;
                    student.Email = model.Email;
                    student.Age = model.Age;
                    student.Phone = model.Phone;
                    student.Gender = model.Gender;
                    student.Status = model.Status;
                    student.Grade = model.Grade ?? 7;
                    student.Stream = model.Stream ?? "A";
                    student.EnrollmentDate = model.EnrollmentDate ?? DateOnly.FromDateTime(DateTime.Today);
                    student.ParentPhone = model.ParentPhone ?? "";
                    student.ParentEmail = model.ParentEmail ?? "";

                    // Process photo if uploaded
                    if (model.Photo != null)
                    {
                        string uniqueFileName = ProcessUploadedPhoto(model.Photo, "students");
                        student.PhotoPath = uniqueFileName;
                    }

                    db.SaveChanges();
                    break;

                default:
                    return BadRequest("Invalid role specified");
            }

            TempData["Success"] = "User updated successfully";
            return RedirectToAction("UserDetails", new { id = model.Id, role = model.Role });
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error updating user: {ex.Message}";
            return View("~/Views/Admin/User/EditUser.cshtml", model);
        }
    }

    // Helper method to process uploaded photos
    private string ProcessUploadedPhoto(IFormFile photo, string folder)
    {
        string uploadsFolder = Path.Combine(env.WebRootPath, "uploads", folder);

        // Create directory if it doesn't exist
        if (!Directory.Exists(uploadsFolder))
        {
            Directory.CreateDirectory(uploadsFolder);
        }

        // Generate a unique file name
        string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(photo.FileName);
        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            photo.CopyTo(fileStream);
        }

        return $"/uploads/{folder}/{uniqueFileName}";
    }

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
            {   // debug purpose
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

    // SEARCH METHODS

    // GET: Admin/SearchTeachers
    [HttpGet]
    public IActionResult SearchTeachers(string term)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
        {
            return Json(Array.Empty<object>());
        }

        var teachers = db.Teachers
            .Where(t => t.Name.Contains(term) || t.Id.Contains(term))
            .Select(t => new
            {
                id = t.Id,
                name = t.Name
            })
            .Take(10)
            .ToList();

        return Json(teachers);
    }

    //=============================================================================
    // CLASSROOM MANAGEMENT
    //=============================================================================

    // CLASSROOM VIEWS & ACTIONS

    // GET: Admin/AddClasses
    public IActionResult AddClasses()
    {
        var currentYear = DateTime.Now.Year;
        var model = new CreateClassroomVM
        {
            AcademicYear = currentYear,
            AvailableYears = Enumerable.Range(currentYear - 1, 5)
                .Select(year => new SelectListItem
                {
                    Value = year.ToString(),
                    Text = $"{year}-{year + 1}",
                    Selected = year == currentYear
                })
                .ToList()
        };

        // Specify the correct view path
        return View("~/Views/Admin/Classes/AddClasses.cshtml", model);
    }

    // POST: Admin/AddClasses
    [HttpPost]
    public IActionResult AddClasses(CreateClassroomVM model, string[] selectedStudentIds)
    {
        if (ModelState.IsValid)
        {
            try
            {
                // Create the classroom record
                var classroom = new Classroom
                {
                    GradeCode = model.GradeCode,
                    Status = "Active",
                    Year = new DateOnly(model.AcademicYear, 1, 1) // Use the selected academic year
                };

                db.Classrooms.Add(classroom);
                db.SaveChanges(); // Save first to get the classroom ID

                // Add students if selected
                if (selectedStudentIds != null && selectedStudentIds.Any())
                {
                    foreach (var studentId in selectedStudentIds)
                    {
                        db.ClassroomStudents.Add(new ClassroomStudent
                        {
                            ClassroomId = classroom.Id,
                            StudentId = studentId
                        });
                    }

                    db.SaveChanges();
                }

                TempData["Success"] = $"Class '{model.GradeCode}' created successfully" +
                    (selectedStudentIds?.Length > 0 ? $" with {selectedStudentIds.Length} students." : ".");

                return RedirectToAction("ViewClasses");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error creating class: {ex.Message}");
            }
        }

        var currentYear = DateTime.Now.Year;
        model.AvailableYears = Enumerable.Range(currentYear - 1, 5)
            .Select(year => new SelectListItem
            {
                Value = year.ToString(),
                Text = $"{year}-{year + 1}",
                Selected = year == model.AcademicYear
            })
            .ToList();

        return View(model);
    }
    // GET: Admin/ViewClasses
    public IActionResult ViewClasses()
    {
        var classrooms = db.Classrooms
            .Include(c => c.Students)
                .ThenInclude(cs => cs.Student)
            .Select(c => new ClassroomVM
            {
                ClassroomId = c.Id,
                GradeCode = c.GradeCode,
                AcademicYear = c.Year.Year,
                Status = c.Status,
                EnrolledStudents = c.Students.Select(s => new StudentVM
                {
                    Id = s.Student.Id,
                    Name = s.Student.Name,
                    Email = s.Student.Email,
                    Grade = s.Student.Grade,
                    Stream = s.Student.Stream,
                    EnrollmentDate = s.Student.EnrollmentDate
                }).ToList(),
                // Get the schedules from ClassSchedule, not ClassSession directly
                Schedules = db.ClassSchedules
                    .Where(cs => cs.ClassroomId == c.Id && cs.Status == "Active")
                    .Select(cs => new ClassScheduleVM
                    {
                        Id = cs.Id,
                        DayOfWeek = cs.DayOfWeek,
                        StartTime = cs.StartTime,
                        EndTime = cs.EndTime,
                        SubjectName = cs.Subject.Name,
                        TeacherName = cs.Teacher.Name,
                        TermName = cs.Term.Name
                    }).ToList()
            })
            .ToList();

        return View("~/Views/Admin/Classes/ViewClasses.cshtml", classrooms);
    }

    //// POST: Admin/UpdateClassroom
    //[HttpPost]
    //public IActionResult UpdateClassroom(int classroomId, int academicYear, string status)
    //{
    //    try
    //    {
    //        var classroom = db.Classrooms.Find(classroomId);
    //        if (classroom == null)
    //        {
    //            return NotFound();
    //        }

    //        // Update properties
    //        classroom.Year = new DateOnly(academicYear, 1, 1);
    //        classroom.Status = status;

    //        db.SaveChanges();

    //        TempData["Success"] = "Classroom information updated successfully.";
    //        return RedirectToAction("ClassroomDetails", new { id = classroomId });
    //    }
    //    catch (Exception ex)
    //    {
    //        TempData["Error"] = $"Error updating classroom: {ex.Message}";
    //        return RedirectToAction("ClassroomDetails", new { id = classroomId });
    //    }
    //}

    // GET: Admin/ClassroomDetails/5
    public IActionResult ClassroomDetails(int id)
    {
        var classroom = db.Classrooms
            .Include(c => c.Students)
            .ThenInclude(cs => cs.Student)
            .FirstOrDefault(c => c.Id == id);

        if (classroom == null)
        {
            return NotFound();
        }

        // Get class schedules for this classroom
        var schedules = db.ClassSchedules
            .Where(cs => cs.ClassroomId == id)
            .Where(cs => cs.Status == "Active")
            .Include(cs => cs.Subject)
            .Include(cs => cs.Teacher)
            .Include(cs => cs.Term)
            .ToList();

        var viewModel = new ClassroomVM
        {
            ClassroomId = classroom.Id,
            GradeCode = classroom.GradeCode,
            AcademicYear = classroom.Year.Year,
            Status = classroom.Status,
            // Map from schedules instead of sessions
            SubjectId = schedules.FirstOrDefault()?.SubjectId ?? 0,
            SubjectName = schedules.FirstOrDefault()?.Subject.Name ?? "Not Assigned",
            TeacherId = schedules.FirstOrDefault()?.TeacherId ?? "Not Assigned",
            TeacherName = schedules.FirstOrDefault()?.Teacher.Name ?? "Not Assigned",
            Schedules = schedules.Select(s => new ClassScheduleVM
            {
                Id = s.Id,
                DayOfWeek = s.DayOfWeek,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                SubjectName = s.Subject.Name,
                TeacherName = s.Teacher.Name,
                TermName = s.Term.Name
            }).ToList(),
            EnrolledStudents = classroom.Students.Select(s => new StudentVM
            {
                Id = s.Student.Id,
                Name = s.Student.Name,
                Email = s.Student.Email,
                Grade = s.Student.Grade,
                Stream = s.Student.Stream,
                EnrollmentDate = s.Student.EnrollmentDate
            }).ToList()
        };

        return View("~/Views/Admin/Classes/ClassroomDetails.cshtml", viewModel);
    }

    // POST: Admin/UpdateClassroom
    [HttpPost]
    public IActionResult UpdateClassroom(int classroomId, int academicYear, string status)
    {
        try
        {
            var classroom = db.Classrooms.Find(classroomId);
            if (classroom == null)
            {
                return NotFound();
            }

            // Update properties
            classroom.Year = new DateOnly(academicYear, 1, 1);
            classroom.Status = status;

            db.SaveChanges();

            TempData["Success"] = "Classroom information updated successfully.";
            return RedirectToAction("ClassroomDetails", new { id = classroomId });
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error updating classroom: {ex.Message}";
            return RedirectToAction("ClassroomDetails", new { id = classroomId });
        }
    }

    //=============================================================================
    // STUDENT MANAGEMENT
    //=============================================================================

    // STUDENT LISTING & FILTERING

    // GET: Admin/GetStudentsByGrade
    [HttpGet]
    public IActionResult GetStudentsByGrade(int? grade = null, string stream = null, string gradeCode = null, bool usePartialView = false)
    {
        try
        {
            // Parse grade code if provided instead of separate parameters
            if (!grade.HasValue && !string.IsNullOrEmpty(gradeCode))
            {
                var match = System.Text.RegularExpressions.Regex.Match(gradeCode, @"^(\d+)([A-Za-z]+)$");
                if (match.Success && match.Groups.Count >= 3)
                {
                    if (int.TryParse(match.Groups[1].Value, out var parsedGrade))
                    {
                        grade = parsedGrade;
                        stream = match.Groups[2].Value;
                    }
                }
            }

            if (!grade.HasValue || string.IsNullOrEmpty(stream))
            {
                return usePartialView
                    ? PartialView("_StudentList", new List<StudentSelectVM>())
                    : Json(new { error = "Invalid grade or stream", count = 0, students = Array.Empty<object>() });
            }

            var students = db.Students
                .Where(s => s.Grade == grade.Value && s.Stream == stream && s.Status == "Active")
                .ToList();

            if (usePartialView)
            {
                var studentVMs = students.Select(s => new StudentSelectVM
                {
                    Id = s.Id,
                    Name = s.Name,
                    Email = s.Email,
                    Grade = s.Grade,
                    Stream = s.Stream,
                    EnrollmentDate = s.EnrollmentDate,
                    IsSelected = false
                }).ToList();

                return PartialView("_StudentList", studentVMs);
            }
            else
            {
                // Original JSON response for backward compatibility
                var studentData = students.Select(s => new
                {
                    id = s.Id,
                    name = s.Name,
                    email = s.Email,
                    enrollmentDate = s.EnrollmentDate
                }).ToList();

                return Json(new { success = true, count = studentData.Count, students = studentData });
            }
        }
        catch (Exception ex)
        {
            return usePartialView
                ? PartialView("_StudentList", new List<StudentSelectVM>())
                : Json(new { error = ex.Message, count = 0, students = Array.Empty<object>() });
        }
    }

    // GET: Admin/FilterStudents
    [HttpGet]
    public IActionResult FilterStudents(int classroomId, int? grade = null, string stream = null, string search = null)
    {
        try
        {
            // Get ALL enrolled student IDs from any classroom
            var allEnrolledStudentIds = db.ClassroomStudents
                .Select(cs => cs.StudentId)
                .Distinct()
                .ToList();

            // Base query - active students not in ANY classroom
            var query = db.Students.Where(s => s.Status == "Active" && !allEnrolledStudentIds.Contains(s.Id));

            // Apply filters if provided
            if (grade.HasValue)
            {
                query = query.Where(s => s.Grade == grade.Value);
            }

            if (!string.IsNullOrEmpty(stream))
            {
                query = query.Where(s => s.Stream == stream);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(s => s.Name.Contains(search) || s.Id.Contains(search) || s.Email.Contains(search));
            }

            // Get filtered students
            var students = query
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

            return PartialView("_StudentList", students);
        }
        catch (Exception ex)
        {
            // Return error in partial view
            return PartialView("_ErrorPartial", $"Error filtering students: {ex.Message}");
        }
    }

    // STUDENT ASSIGNMENT TO CLASSES

    // GET: Admin/AddStudentsToClass/
    public IActionResult AddStudentsToClass(int id)
    {
        // Get the classroom
        var classroom = db.Classrooms
            .Include(c => c.Students)
                .ThenInclude(cs => cs.Student)
            .FirstOrDefault(c => c.Id == id);

        if (classroom == null)
        {
            return NotFound();
        }

        // Get all student IDs that are enrolled in ANY classroom
        var allEnrolledStudentIds = db.ClassroomStudents
            .Select(cs => cs.StudentId)
            .Distinct()
            .ToList();

        // Get all available students (excluding those already enrolled in ANY classroom)
        var availableStudents = db.Students
            .Where(s => s.Status == "Active" && !allEnrolledStudentIds.Contains(s.Id))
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

        // Get list of unique grades and streams for filtering
        var availableGrades = db.Students
            .Where(s => s.Status == "Active")
            .Select(s => s.Grade)
            .Distinct()
            .OrderBy(g => g)
            .ToList();

        var availableStreams = db.Students
            .Where(s => s.Status == "Active")
            .Select(s => s.Stream)
            .Distinct()
            .OrderBy(s => s)
            .ToList();

        var viewModel = new AddStudentsToClassroomVM
        {
            ClassroomId = classroom.Id,
            GradeCode = classroom.GradeCode,
            AcademicYear = classroom.Year.Year,
            CurrentStudentsCount = classroom.Students.Count,
            AvailableStudents = availableStudents,
            AvailableGrades = availableGrades,
            AvailableStreams = availableStreams
        };

        return View("~/Views/Admin/Classes/AddStudentsToClass.cshtml", viewModel);
    }

    // POST: Admin/AddStudentsToClass
    [HttpPost]
    public IActionResult AddStudentsToClass(AddStudentsToClassroomVM model)
    {
        // Validate classroom ID
        var classroom = db.Classrooms.Find(model.ClassroomId);
        if (classroom == null)
        {
            TempData["Error"] = "Classroom not found.";
            return RedirectToAction("ViewClasses");
        }

        // If no students selected, show message but don't treat as error
        if (model.SelectedStudentIds == null || !model.SelectedStudentIds.Any())
        {
            TempData["Info"] = "No students were selected to add.";
            return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
        }

        try
        {
            // Get existing classroom students to avoid duplicates
            var existingStudentIds = db.ClassroomStudents
                .Where(cs => cs.ClassroomId == model.ClassroomId)
                .Select(cs => cs.StudentId)
                .ToList();

            // Only add students that aren't already in the classroom
            var newStudentIds = model.SelectedStudentIds
                .Where(id => !existingStudentIds.Contains(id))
                .ToList();

            // Add new students to classroom
            foreach (var studentId in newStudentIds)
            {
                db.ClassroomStudents.Add(new ClassroomStudent
                {
                    ClassroomId = model.ClassroomId,
                    StudentId = studentId
                });
            }

            db.SaveChanges();

            TempData["Success"] = $"{newStudentIds.Count} students added to classroom {classroom.GradeCode}.";
            // Use RedirectToAction instead of returning the view directly
            return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error adding students: {ex.Message}";
            return RedirectToAction("AddStudentsToClass", new { id = model.ClassroomId });
        }
    }

    // Legacy/disabled API method - kept for reference
    // POST: Admin/AddStudentsToClassroom
    //[HttpPost]
    //public IActionResult AddStudentsToClassroom(int classroomId, string[] studentIds)
    //{
    //    if (studentIds == null || !studentIds.Any())
    //    {
    //        return Json(new { success = false, message = "No students selected" });
    //    }

    //    try
    //    {
    //        // Get the classroom
    //        var classroom = db.Classrooms.Find(classroomId);
    //        if (classroom == null)
    //        {
    //            return Json(new { success = false, message = "Classroom not found" });
    //        }

    //        // Get existing classroom students to avoid duplicates
    //        var existingStudentIds = db.ClassroomStudents
    //            .Where(cs => cs.ClassroomId == classroomId)
    //            .Select(cs => cs.StudentId)
    //            .ToList();

    //        // Only add students that aren't already in the classroom
    //        var newStudentIds = studentIds.Where(id => !existingStudentIds.Contains(id)).ToList();

    //        // Add new students to classroom
    //        foreach (var studentId in newStudentIds)
    //        {
    //            db.ClassroomStudents.Add(new ClassroomStudent
    //            {
    //                ClassroomId = classroomId,
    //                StudentId = studentId
    //            });
    //        }

    //        db.SaveChanges();

    //        return Json(new 
    //        { 
    //            success = true, 
    //            message = $"{newStudentIds.Count} students added to classroom {classroom.GradeCode}",
    //            totalStudents = existingStudentIds.Count + newStudentIds.Count
    //        });
    //    }
    //    catch (Exception ex)
    //    {
    //        return Json(new { success = false, message = $"Error: {ex.Message}" });
    //    }
    //}

    //=============================================================================
    // TERM MANAGEMENT
    //=============================================================================

    // GET: Admin/ViewTerms
    public IActionResult ViewTerms()
    {
        var terms = db.Terms
            .Include(t => t.ClassSchedules)
            .Select(t => new TermVM
            {
                Id = t.Id,
                Name = t.Name,
                StartDate = t.StartDate.ToDateTime(TimeOnly.MinValue),
                EndDate = t.EndDate.ToDateTime(TimeOnly.MinValue),
                ClassScheduleCount = t.ClassSchedules.Count
            })
            .ToList();

        return View(terms);
    }

    // GET: Admin/AddTerm
    public IActionResult AddTerm()
    {
        var model = new CreateTermVM
        {
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddMonths(6)
        };
        return View(model);
    }

    // POST: Admin/AddTerm
    [HttpPost]
    public IActionResult AddTerm(CreateTermVM model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var term = new Term
                {
                    Name = model.Name,
                    StartDate = DateOnly.FromDateTime(model.StartDate),
                    EndDate = DateOnly.FromDateTime(model.EndDate)
                };

                db.Terms.Add(term);
                db.SaveChanges();

                TempData["Success"] = $"Term '{model.Name}' added successfully.";
                return RedirectToAction("ViewTerms");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error adding term: {ex.Message}");
            }
        }

        return View(model);
    }

    // GET: Admin/TermDetails/5
    public IActionResult TermDetails(int id)
    {
        var term = db.Terms
            .Include(t => t.ClassSchedules)
                .ThenInclude(cs => cs.Classroom)
            .Include(t => t.ClassSchedules)
                .ThenInclude(cs => cs.Subject)
            .Include(t => t.ClassSchedules)
                .ThenInclude(cs => cs.Teacher)
            .FirstOrDefault(t => t.Id == id);

        if (term == null)
        {
            return NotFound();
        }

        var viewModel = new TermVM
        {
            Id = term.Id,
            Name = term.Name,
            StartDate = term.StartDate.ToDateTime(TimeOnly.MinValue),
            EndDate = term.EndDate.ToDateTime(TimeOnly.MinValue),
            ClassScheduleCount = term.ClassSchedules.Count
        };

        return View(viewModel);
    }

    // Helper method to create a default term if none exists
    private Term CreateDefaultTerm()
    {
        var term = new Term
        {
            Name = "Default Term",
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            EndDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1))
        };

        db.Terms.Add(term);
        db.SaveChanges();
        return term;
    }

    //=============================================================================
    // SCHEDULE MANAGEMENT
    //=============================================================================

    // CLASS SCHEDULE VIEWS & ACTIONS

    // GET: Admin/AddClassSchedule
    public IActionResult AddClassSchedule(int? termId = null)
    {
        var viewModel = new CreateClassScheduleVM
        {
            TermId = termId ?? 0,
            StartTime = new TimeSpan(9, 0, 0), // Default to 9:00 AM
            EndTime = new TimeSpan(10, 0, 0),  // Default to 10:00 AM

            AvailableTerms = db.Terms
                .Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name,
                    Selected = termId.HasValue && t.Id == termId.Value
                })
                .ToList(),

            AvailableClassrooms = db.Classrooms
                .Where(c => c.Status == "Active")
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.GradeCode
                })
                .ToList(),

            AvailableSubjects = db.Subjects
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectId.ToString(),
                    Text = $"{s.Name} ({s.SubjectCode})"
                })
                .ToList(),

            AvailableTeachers = db.Teachers
                .Where(t => t.Status == "Active")
                .Select(t => new SelectListItem
                {
                    Value = t.Id,
                    Text = t.Name
                })
                .ToList()
        };

        return View("~/Views/Admin/Classes/AddClassSchedule.cshtml", viewModel);
    }

    // POST: Admin/AddClassSchedule
    [HttpPost]
    public IActionResult AddClassSchedule(CreateClassScheduleVM model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                // Get the term for date range
                var term = db.Terms.Find(model.TermId);
                if (term == null)
                {
                    ModelState.AddModelError("TermId", "Selected term not found.");
                    PrepareAddClassScheduleViewModel(model);
                    return View(model);
                }

                // Validate start time (must start at or after 8:00)
                if (model.StartTime < new TimeSpan(8, 0, 0))
                {
                    ModelState.AddModelError("", "Schedule must start at or after 8:00 AM.");
                    PrepareAddClassScheduleViewModel(model);
                    return View(model);
                }

                // Validate end time (must end by 18:00)
                if (model.EndTime > new TimeSpan(18, 0, 0))
                {
                    ModelState.AddModelError("", "Schedule must end by 6:00 PM (18:00).");
                    PrepareAddClassScheduleViewModel(model);
                    return View(model);
                }

                // Validate schedule duration (must be more than 30 minutes)
                TimeSpan duration = model.EndTime - model.StartTime;
                if (duration.TotalMinutes <= 30)
                {
                    ModelState.AddModelError("", "Schedule duration must be more than 30 minutes.");
                    PrepareAddClassScheduleViewModel(model);
                    return View(model);
                }

                // Check for schedule conflicts
                if (HasScheduleConflict(model.ClassroomId, model.TeacherId, model.DayOfWeek,
                    model.StartTime, model.EndTime))
                {
                    ModelState.AddModelError("", "There is a scheduling conflict. This time slot is already booked.");
                    PrepareAddClassScheduleViewModel(model);
                    return View(model);
                }

                // Create the class schedule record
                var classSchedule = new ClassSchedule
                {
                    TermId = model.TermId,
                    ClassroomId = model.ClassroomId,
                    SubjectId = model.SubjectId,
                    TeacherId = model.TeacherId,
                    DayOfWeek = model.DayOfWeek,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    Status = "Active" // Set the initial status to Active
                };

                db.ClassSchedules.Add(classSchedule);
                db.SaveChanges();

                // Generate class sessions if requested
                if (model.GenerateSessions)
                {
                    // Find all dates of the selected day of week within the term
                    var sessions = GetDatesOfDayInRange(
                        model.DayOfWeek,
                        term.StartDate.ToDateTime(TimeOnly.MinValue),
                        term.EndDate.ToDateTime(TimeOnly.MinValue));

                    foreach (var date in sessions)
                    {
                        var session = new ClassSession
                        {
                            ClassScheduleId = classSchedule.Id,
                            SessionDate = DateOnly.FromDateTime(date),
                            IsCancelled = false,
                            ClassroomId = model.ClassroomId,
                            SubjectId = model.SubjectId,
                            TeacherId = model.TeacherId
                        };

                        db.ClassSessions.Add(session);
                    }

                    db.SaveChanges();
                    TempData["Success"] = $"Class schedule and {sessions.Count} class sessions created successfully.";
                }
                else
                {
                    TempData["Success"] = "Class schedule created successfully.";
                }

                return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error creating class schedule: {ex.Message}");
            }
        }

        PrepareAddClassScheduleViewModel(model);
        return View("~/Views/Admin/Classes/AddClassSchedule.cshtml", model);
    }

    // GET: Admin/AddUniqueClassSession
    public IActionResult AddUniqueClassSession(int? classroomId = null)
    {
        var viewModel = new CreateUniqueClassSessionVM
        {
            ClassroomId = classroomId ?? 0,
            StartTime = new TimeSpan(9, 0, 0), // Default to 9:00 AM
            EndTime = new TimeSpan(10, 0, 0),  // Default to 10:00 AM

            AvailableClassrooms = db.Classrooms
                .Where(c => c.Status == "Active")
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.GradeCode,
                    Selected = classroomId.HasValue && c.Id == classroomId.Value
                })
                .ToList(),

            AvailableSubjects = db.Subjects
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectId.ToString(),
                    Text = $"{s.Name} ({s.SubjectCode})"
                })
                .ToList(),

            AvailableTeachers = db.Teachers
                .Where(t => t.Status == "Active")
                .Select(t => new SelectListItem
                {
                    Value = t.Id,
                    Text = t.Name
                })
                .ToList()
        };

        return View("~/Views/Admin/Classes/AddUniqueClassSession.cshtml", viewModel);
    }

    // POST: Admin/AddUniqueClassSession
    [HttpPost]
    public IActionResult AddUniqueClassSession(CreateUniqueClassSessionVM model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                // Validate start time (must start at or after 8:00)
                if (model.StartTime < new TimeSpan(8, 0, 0))
                {
                    ModelState.AddModelError("", "Schedule must start at or after 8:00 AM.");
                    PrepareUniqueClassSessionViewModel(model);
                    return View(model);
                }

                // Validate end time (must end by 18:00)
                if (model.EndTime > new TimeSpan(18, 0, 0))
                {
                    ModelState.AddModelError("", "Schedule must end by 6:00 PM (18:00).");
                    PrepareUniqueClassSessionViewModel(model);
                    return View(model);
                }

                // Validate schedule duration (must be more than 30 minutes)
                TimeSpan duration = model.EndTime - model.StartTime;
                if (duration.TotalMinutes <= 30)
                {
                    ModelState.AddModelError("", "Schedule duration must be more than 30 minutes.");
                    PrepareUniqueClassSessionViewModel(model);
                    return View(model);
                }

                // Get the day of week from the session date
                DayOfWeek sessionDayOfWeek = model.SessionDate.DayOfWeek;

                // Find or create a default term to use (required by ClassSchedule)
                var defaultTerm = db.Terms.FirstOrDefault() ??
                                 CreateDefaultTerm();

                // Create a class schedule for this one-time session
                var classSchedule = new ClassSchedule
                {
                    TermId = defaultTerm.Id,
                    ClassroomId = model.ClassroomId,
                    SubjectId = model.SubjectId,
                    TeacherId = model.TeacherId,
                    DayOfWeek = sessionDayOfWeek,  // Use day of week from session date
                    StartTime = model.StartTime,
                    EndTime = model.EndTime
                };

                // Check for scheduling conflicts on the specific date
                bool hasConflict = CheckSessionConflict(model);
                if (hasConflict)
                {
                    ModelState.AddModelError("", "This class time conflicts with an existing class session on this date.");
                    PrepareUniqueClassSessionViewModel(model);
                    return View(model);
                }

                // Save the schedule first to get ID
                db.ClassSchedules.Add(classSchedule);
                db.SaveChanges();

                // Create the one-time session linked to the schedule
                var classSession = new ClassSession
                {
                    ClassScheduleId = classSchedule.Id,
                    SessionDate = DateOnly.FromDateTime(model.SessionDate),
                    IsCancelled = false,
                    ClassroomId = model.ClassroomId,
                    SubjectId = model.SubjectId,
                    TeacherId = model.TeacherId
                };

                db.ClassSessions.Add(classSession);
                db.SaveChanges();

                TempData["Success"] = "Special class session created successfully.";
                return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error adding class session: {ex.Message}");
            }
        }

        PrepareUniqueClassSessionViewModel(model);
        return View("~/Views/Admin/Classes/AddUniqueClassSession.cshtml", model);
    }

    // GET: Admin/EditClassSchedule/5
    public IActionResult EditClassSchedule(int id)
    {
        var schedule = db.ClassSchedules
            .Include(cs => cs.Subject)
            .Include(cs => cs.Teacher)
            .Include(cs => cs.Term)
            .Include(cs => cs.Classroom)
            .FirstOrDefault(cs => cs.Id == id);

        if (schedule == null)
        {
            return NotFound();
        }

        var viewModel = new EditClassScheduleVM
        {
            Id = schedule.Id,
            TermId = schedule.TermId,
            ClassroomId = schedule.ClassroomId,
            SubjectId = schedule.SubjectId,
            TeacherId = schedule.TeacherId,
            DayOfWeek = schedule.DayOfWeek,
            StartTime = schedule.StartTime,
            EndTime = schedule.EndTime,
            ClassroomName = schedule.Classroom.GradeCode,
            Status = schedule.Status,

            AvailableTerms = db.Terms
                .Select(t => new SelectListItem
                {
                    Value = t.Id.ToString(),
                    Text = t.Name,
                    Selected = t.Id == schedule.TermId
                })
                .ToList(),

            AvailableSubjects = db.Subjects
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectId.ToString(),
                    Text = $"{s.Name} ({s.SubjectCode})",
                    Selected = s.SubjectId == schedule.SubjectId
                })
                .ToList(),

            AvailableTeachers = db.Teachers
                .Where(t => t.Status == "Active")
                .Select(t => new SelectListItem
                {
                    Value = t.Id,
                    Text = t.Name,
                    Selected = t.Id == schedule.TeacherId
                })
                .ToList()
        };

        return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", viewModel);
    }

    // POST: Admin/EditClassSchedule/5
    [HttpPost]
    public IActionResult EditClassSchedule(EditClassScheduleVM model)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var schedule = db.ClassSchedules.Find(model.Id);
                if (schedule == null)
                {
                    return NotFound();
                }

                // Validate schedule duration (must be more than 30 minutes)
                TimeSpan duration = model.EndTime - model.StartTime;
                if (duration.TotalMinutes <= 30)
                {
                    ModelState.AddModelError("", "Schedule duration must be more than 30 minutes.");
                    PrepareEditClassScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
                }

                // Validate end time (must end by 18:00)
                if (model.EndTime > new TimeSpan(18, 0, 0))
                {
                    ModelState.AddModelError("", "Schedule must end by 6:00 PM (18:00).");
                    PrepareEditClassScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
                }

                // Check for schedule conflicts
                if (HasScheduleConflict(model.ClassroomId, model.TeacherId, model.DayOfWeek,
                    model.StartTime, model.EndTime, model.Id))
                {
                    ModelState.AddModelError("", "There is a scheduling conflict. This time slot is already booked.");
                    PrepareEditClassScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
                }

                // Update schedule properties
                schedule.TermId = model.TermId;
                schedule.SubjectId = model.SubjectId;
                schedule.TeacherId = model.TeacherId;
                schedule.DayOfWeek = model.DayOfWeek;
                schedule.StartTime = model.StartTime;
                schedule.EndTime = model.EndTime;

                db.SaveChanges();

                // Update associated class sessions if needed
                if (model.UpdateSessions)
                {
                    var sessions = db.ClassSessions
                        .Where(cs => cs.ClassScheduleId == model.Id && !cs.IsCancelled)
                        .ToList();

                    foreach (var session in sessions)
                    {
                        session.SubjectId = model.SubjectId;
                        session.TeacherId = model.TeacherId;
                    }

                    db.SaveChanges();
                }

                TempData["Success"] = "Class schedule updated successfully.";
                return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error updating class schedule: {ex.Message}");
            }
        }

        PrepareEditClassScheduleViewModel(model);
        return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
    }

    // POST: Admin/DeleteClassSchedule
    [HttpPost]
    public IActionResult DeleteClassSchedule(int id, int classroomId, string cancellationReason)
    {
        try
        {
            var schedule = db.ClassSchedules
                .Include(cs => cs.ClassSessions)
                .FirstOrDefault(cs => cs.Id == id);

            if (schedule == null)
            {
                return NotFound();
            }

            // Format the cancellation reason
            var reason = string.IsNullOrWhiteSpace(cancellationReason)
                ? "Schedule removed by administrator"
                : cancellationReason.Trim();

            // Mark all associated class sessions as cancelled
            foreach (var session in schedule.ClassSessions.ToList())
            {
                // Mark as cancelled
                session.IsCancelled = true;
                session.CancellationReason = reason;
            }

            // Mark the schedule as inactive (soft delete) instead of removing it
            schedule.Status = "Inactive";

            // Save changes
            db.SaveChanges();

            TempData["Success"] = "Class schedule deactivated successfully. All associated sessions have been marked as cancelled.";
            return RedirectToAction("ClassroomDetails", new { id = classroomId });
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error deactivating class schedule: {ex.Message}";
            return RedirectToAction("ClassroomDetails", new { id = classroomId });
        }
    }

    // SCHEDULING HELPER METHODS

    // Helper method to prepare view model for class schedule creation
    private void PrepareAddClassScheduleViewModel(CreateClassScheduleVM model)
    {
        model.AvailableTerms = db.Terms
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = t.Name,
                Selected = t.Id == model.TermId
            })
            .ToList();

        model.AvailableClassrooms = db.Classrooms
            .Where(c => c.Status == "Active")
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.GradeCode,
                Selected = c.Id == model.ClassroomId
            })
            .ToList();

        model.AvailableSubjects = db.Subjects
            .Select(s => new SelectListItem
            {
                Value = s.SubjectId.ToString(),
                Text = $"{s.Name} ({s.SubjectCode})",
                Selected = s.SubjectId == model.SubjectId
            })
            .ToList();

        model.AvailableTeachers = db.Teachers
            .Where(t => t.Status == "Active")
            .Select(t => new SelectListItem
            {
                Value = t.Id,
                Text = t.Name,
                Selected = t.Id == model.TeacherId
            })
            .ToList();
    }

    // Helper method to prepare view model for class schedule editing
    private void PrepareEditClassScheduleViewModel(EditClassScheduleVM model)
    {
        model.AvailableTerms = db.Terms
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = t.Name,
                Selected = t.Id == model.TermId
            })
            .ToList();

        model.AvailableSubjects = db.Subjects
            .Select(s => new SelectListItem
            {
                Value = s.SubjectId.ToString(),
                Text = $"{s.Name} ({s.SubjectCode})",
                Selected = s.SubjectId == model.SubjectId
            })
            .ToList();

        model.AvailableTeachers = db.Teachers
            .Where(t => t.Status == "Active")
            .Select(t => new SelectListItem
            {
                Value = t.Id,
                Text = t.Name,
                Selected = t.Id == model.TeacherId
            })
            .ToList();
    }

    // Helper method for the unique class session view model
    private void PrepareUniqueClassSessionViewModel(CreateUniqueClassSessionVM model)
    {
        model.AvailableClassrooms = db.Classrooms
            .Where(c => c.Status == "Active")
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.GradeCode,
                Selected = c.Id == model.ClassroomId
            })
            .ToList();

        model.AvailableSubjects = db.Subjects
            .Select(s => new SelectListItem
            {
                Value = s.SubjectId.ToString(),
                Text = $"{s.Name} ({s.SubjectCode})",
                Selected = s.SubjectId == model.SubjectId
            })
            .ToList();

        model.AvailableTeachers = db.Teachers
            .Where(t => t.Status == "Active")
            .Select(t => new SelectListItem
            {
                Value = t.Id,
                Text = t.Name,
                Selected = t.Id == model.TeacherId
            })
            .ToList();
    }

    // Helper method to check for schedule conflicts
    private bool HasScheduleConflict(int classroomId, string teacherId, DayOfWeek dayOfWeek,
    TimeSpan startTime, TimeSpan endTime, int? currentScheduleId = null)
    {
        // Start with all active schedules for the same day of week
        var query = db.ClassSchedules
            .Where(cs => cs.DayOfWeek == dayOfWeek && cs.Status == "Active");

        // Exclude the current schedule if we're editing
        if (currentScheduleId.HasValue)
        {
            query = query.Where(cs => cs.Id != currentScheduleId.Value);
        }

        // Check for classroom conflicts
        bool classroomConflict = query
            .Where(cs => cs.ClassroomId == classroomId)
            .Any(cs =>
                (cs.StartTime <= startTime && cs.EndTime > startTime) ||
                (cs.StartTime < endTime && cs.EndTime >= endTime) ||
                (cs.StartTime >= startTime && cs.EndTime <= endTime));

        // Check for teacher conflicts
        bool teacherConflict = query
            .Where(cs => cs.TeacherId == teacherId)
            .Any(cs =>
                (cs.StartTime <= startTime && cs.EndTime > startTime) ||
                (cs.StartTime < endTime && cs.EndTime >= endTime) ||
                (cs.StartTime >= startTime && cs.EndTime <= endTime));

        return classroomConflict || teacherConflict;
    }

    // Helper method to check for session conflicts on a specific date
    private bool CheckSessionConflict(CreateUniqueClassSessionVM model)
    {
        var sessionDate = DateOnly.FromDateTime(model.SessionDate);

        // Get all sessions on that date
        var sessionsOnDate = db.ClassSessions
            .Where(cs => cs.SessionDate == sessionDate)
            .Include(cs => cs.ClassSchedule)
            .ToList();

        // Check teacher conflicts
        bool teacherConflict = sessionsOnDate.Any(cs =>
            cs.TeacherId == model.TeacherId &&
            ((cs.ClassSchedule.StartTime <= model.StartTime && cs.ClassSchedule.EndTime > model.StartTime) ||
             (cs.ClassSchedule.StartTime < model.EndTime && cs.ClassSchedule.EndTime >= model.EndTime) ||
             (cs.ClassSchedule.StartTime >= model.StartTime && cs.ClassSchedule.EndTime <= model.EndTime)));

        // Check classroom conflicts
        bool classroomConflict = sessionsOnDate.Any(cs =>
            cs.ClassroomId == model.ClassroomId &&
            ((cs.ClassSchedule.StartTime <= model.StartTime && cs.ClassSchedule.EndTime > model.StartTime) ||
             (cs.ClassSchedule.StartTime < model.EndTime && cs.ClassSchedule.EndTime >= model.EndTime) ||
             (cs.ClassSchedule.StartTime >= model.StartTime && cs.ClassSchedule.EndTime <= model.EndTime)));

        return teacherConflict || classroomConflict;
    }

    // Helper method to find dates of a specific day of week in a date range
    private List<DateTime> GetDatesOfDayInRange(DayOfWeek targetDayOfWeek, DateTime startDate, DateTime endDate)
    {
        var result = new List<DateTime>();

        // Find the first occurrence of the target day of week
        var currentDate = startDate;
        while (currentDate.DayOfWeek != targetDayOfWeek)
        {
            currentDate = currentDate.AddDays(1);
            if (currentDate > endDate) return result; // No occurrences in the range
        }

        // Add all occurrences of the target day
        while (currentDate <= endDate)
        {
            result.Add(currentDate);
            currentDate = currentDate.AddDays(7); // Jump to next week
        }

        return result;
    }

    // GET: Admin/ManageSession/5
    public IActionResult ManageSession(int id)
    {
        var session = db.ClassSessions
            .Include(cs => cs.ClassSchedule)
            .Include(cs => cs.Classroom)
            .Include(cs => cs.Subject)
            .Include(cs => cs.Teacher)
            .FirstOrDefault(cs => cs.Id == id);

        if (session == null)
        {
            TempData["Error"] = "Session not found.";
            return RedirectToAction("ViewClasses");
        }

        // Pass the term ID for use in navigation
        ViewBag.TermId = session.ClassSchedule.TermId;

        var viewModel = new ManageSessionVM
        {
            SessionId = session.Id,
            ClassroomId = session.ClassroomId,
            ClassroomName = session.Classroom.GradeCode,
            SubjectId = session.SubjectId,
            SubjectName = session.Subject.Name,
            TeacherId = session.TeacherId,
            TeacherName = session.Teacher.Name,
            SessionDate = session.SessionDate,
            StartTime = session.ClassSchedule.StartTime,
            EndTime = session.ClassSchedule.EndTime,
            IsCancelled = session.IsCancelled,
            CancellationReason = session.CancellationReason,

            // Populate dropdowns
            AvailableSubjects = db.Subjects
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectId.ToString(),
                    Text = $"{s.Name} ({s.SubjectCode})",
                    Selected = s.SubjectId == session.SubjectId
                })
                .ToList(),

            AvailableTeachers = db.Teachers
                .Where(t => t.Status == "Active")
                .Select(t => new SelectListItem
                {
                    Value = t.Id,
                    Text = t.Name,
                    Selected = t.Id == session.TeacherId
                })
                .ToList()
        };

        return View("~/Views/Admin/Session/ManageSession.cshtml", viewModel);
    }

    // POST: Admin/ManageSession/5
    [HttpPost]
    public IActionResult ManageSession(ManageSessionVM model)
    {
        if (!ModelState.IsValid)
        {
            // Re-populate dropdowns on validation error
            model.AvailableSubjects = db.Subjects
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectId.ToString(),
                    Text = $"{s.Name} ({s.SubjectCode})",
                    Selected = s.SubjectId == model.SubjectId
                })
                .ToList();

            model.AvailableTeachers = db.Teachers
                .Where(t => t.Status == "Active")
                .Select(t => new SelectListItem
                {
                    Value = t.Id,
                    Text = t.Name,
                    Selected = t.Id == model.TeacherId
                })
                .ToList();

            return View("~/Views/Admin/Session/ManageSession.cshtml", model);
        }

        try
        {
            var session = db.ClassSessions
                .Include(cs => cs.ClassSchedule)
                .FirstOrDefault(cs => cs.Id == model.SessionId);

            if (session == null)
            {
                TempData["Error"] = "Session not found.";
                return RedirectToAction("ViewClasses");
            }

            // Update session properties
            session.SubjectId = model.SubjectId;
            session.TeacherId = model.TeacherId;
            session.SessionDate = model.SessionDate;
            session.IsCancelled = model.IsCancelled;
            session.CancellationReason = model.IsCancelled ? model.CancellationReason : null;

            // Update time if provided (from the time edit section)
            if (Request.Form.ContainsKey("StartTime") && Request.Form.ContainsKey("EndTime"))
            {
                if (TimeSpan.TryParse(Request.Form["StartTime"], out TimeSpan startTime) &&
                    TimeSpan.TryParse(Request.Form["EndTime"], out TimeSpan endTime))
                {
                    // Validate times (ensure end time is after start time and both are within reasonable hours)
                    if (endTime > startTime &&
                        startTime >= TimeSpan.FromHours(7) &&
                        endTime <= TimeSpan.FromHours(19))
                    {
                        // Only update the class schedule if this session uses a unique one
                        // or if this is the only session using this schedule
                        var sessionsWithSameSchedule = db.ClassSessions
                            .Where(cs => cs.ClassScheduleId == session.ClassScheduleId)
                            .Count();

                        if (sessionsWithSameSchedule == 1)
                        {
                            // Update the existing schedule
                            session.ClassSchedule.StartTime = startTime;
                            session.ClassSchedule.EndTime = endTime;
                        }
                        else
                        {
                            // Create a new schedule just for this session
                            var newSchedule = new ClassSchedule
                            {
                                TermId = session.ClassSchedule.TermId,
                                ClassroomId = session.ClassroomId,
                                SubjectId = model.SubjectId,
                                TeacherId = model.TeacherId,
                                DayOfWeek = session.SessionDate.DayOfWeek,
                                StartTime = startTime,
                                EndTime = endTime,
                                Status = "Active"
                            };

                            db.ClassSchedules.Add(newSchedule);
                            db.SaveChanges();

                            // Update the session to use the new schedule
                            session.ClassScheduleId = newSchedule.Id;
                        }
                    }
                    else
                    {
                        TempData["Warning"] = "Invalid time range. Start time must be before end time, and both must be within school hours (7:00 - 19:00).";
                    }
                }
            }

            db.SaveChanges();

            TempData["Success"] = "Class session updated successfully.";

            // Redirect back to the classroom details page
            return RedirectToAction("ViewSessions");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error updating class session: {ex.Message}";
            return View("~/Views/Admin/Session/ManageSession.cshtml", model);
        }
    }

    // GET: Admin/ViewSessions
    [HttpGet]
    public IActionResult ViewSessions(DateTime? date = null, int? classroomId = null, int? subjectId = null, int? termId = null, bool showCancelled = false, int? page = null, string section = "upcoming")
    {
        try
        {
            // Default to page 1 if no page is specified
            int pageNumber = page ?? 1;
            int pageSize = 10; // Show 10 sessions per page

            // Store section for pagination
            ViewBag.Section = section;

            // Get subjects and terms for dropdown lists
            ViewBag.Subjects = db.Subjects.OrderBy(s => s.Name).ToList();
            ViewBag.Terms = db.Terms.OrderByDescending(t => t.StartDate).ToList();
            ViewBag.Classrooms = db.Classrooms.Where(c => c.Status == "Active").OrderBy(c => c.GradeCode).ToList();

            // Start with empty query
            var sessionsQuery = db.ClassSessions
                .Include(cs => cs.ClassSchedule)
                .Include(cs => cs.Classroom)
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .AsQueryable();

            ViewBag.Date = date;
            ViewBag.ClassroomId = classroomId;
            ViewBag.SubjectId = subjectId;
            ViewBag.TermId = termId;
            ViewBag.ShowCancelled = showCancelled;

            // Check if term filter is provided (required filter)
            bool filtersApplied = termId.HasValue && termId.Value > 0;

            if (filtersApplied)
            {
                // Apply term filter - we need to join with ClassSchedule to get TermId
                sessionsQuery = sessionsQuery.Where(cs => cs.ClassSchedule.TermId == termId.Value);

                // Apply classroom filter if provided (optional)
                if (classroomId.HasValue && classroomId.Value > 0)
                {
                    sessionsQuery = sessionsQuery.Where(cs => cs.ClassroomId == classroomId.Value);
                }

                // Apply subject filter if provided (optional)
                if (subjectId.HasValue && subjectId.Value > 0)
                {
                    sessionsQuery = sessionsQuery.Where(cs => cs.SubjectId == subjectId.Value);
                }

                // Apply date filter if provided (optional)
                if (date.HasValue)
                {
                    var sessionDate = DateOnly.FromDateTime(date.Value);
                    sessionsQuery = sessionsQuery.Where(cs => cs.SessionDate == sessionDate);
                }

                // Apply cancelled filter - only include cancelled sessions if checkbox is checked
                if (!showCancelled)
                {
                    sessionsQuery = sessionsQuery.Where(cs => !cs.IsCancelled);
                }
                // Note: If showCancelled is true, we don't add any filter, so ALL sessions are included

                var today = DateOnly.FromDateTime(DateTime.Today);

                // Split the query based on section parameter
                IPagedList<ClassSession> pagedSessions;

                if (section == "past")
                {
                    // Get only past sessions
                    var pastSessionsQuery = sessionsQuery
                        .Where(cs => cs.SessionDate < today)
                        .OrderByDescending(cs => cs.SessionDate) // Most recent past sessions first
                        .ThenBy(cs => cs.ClassSchedule.StartTime);

                    pagedSessions = pastSessionsQuery.ToPagedList(pageNumber, pageSize);
                    ViewBag.SectionTitle = "Past Classes";
                }
                else // default to upcoming
                {
                    // Get only today's and upcoming sessions
                    var upcomingSessionsQuery = sessionsQuery
                        .Where(cs => cs.SessionDate >= today)
                        .OrderBy(cs => cs.SessionDate)
                        .ThenBy(cs => cs.ClassSchedule.StartTime);

                    pagedSessions = upcomingSessionsQuery.ToPagedList(pageNumber, pageSize);
                    ViewBag.SectionTitle = "Upcoming Classes";
                }

                return View("~/Views/Admin/Session/ViewSessions.cshtml", pagedSessions);
            }
            else
            {
                // If filters are not applied, return empty list
                var emptySessions = new List<ClassSession>().ToPagedList(1, 1);
                return View("~/Views/Admin/Session/ViewSessions.cshtml", emptySessions);
            }
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error loading sessions: {ex.Message}";
            return RedirectToAction("Index");
        }
    }
}