using Demo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography.X509Certificates;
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

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult SignUpStudent()
    {
        var model = new StudentSignUpVM
        {
            Id = GenerateUserId("Student"),
            Role = "Student",
            EnrollmentDate = DateOnly.FromDateTime(DateTime.Today) // Set default enrollment date to today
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
                        teacherQuery = teacherQuery.Where(t => t.Department != null && t.Department.Name == department);
                    }

                    users = teacherQuery.Select(t => new UserSummaryVM
                    {
                        Id = t.Id,
                        Name = t.Name,
                        Email = t.Email,
                        Role = t.Role,
                        Status = t.Status,
                        Age = t.Age,
                        Department = t.Department.Name,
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
                    .Where(t => t.Department != null && !string.IsNullOrEmpty(t.Department.Name))
                    .Select(t => t.Department.Name)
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
                        Department = teacher.Department?.Name,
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
                    var departmentName = teacher.Department?.Name;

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
                        Department = teacher.Department?.Name,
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
                    var department = db.Departments.FirstOrDefault(d => d.Name == model.Department);

                    teacher.Name = model.Name;
                    teacher.Email = model.Email;
                    teacher.Age = model.Age;
                    teacher.Phone = model.Phone;
                    teacher.Gender = model.Gender;
                    teacher.Status = model.Status;
                    teacher.Department = department;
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
                    Hash = hp.HashPassword(vm.Password),
                    Age = vm.Age,
                    Phone = vm.Phone ?? "",
                    Gender = vm.Gender,
                    Role = "Student",
                    Status = "Active",
                    Grade = vm.Grade,
                    ParentPhone = vm.ParentPhone,
                    ParentEmail = vm.ParentEmail,
                    EnrollmentDate = vm.EnrollmentDate
                };
                db.Students.Add(student);
                db.SaveChanges();
                TempData["Info"] = "Student registered successfully. Please login.";
                return RedirectToAction("ManageUsers");
            }
            catch (Exception ex)
            {   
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

                var department = db.Departments.FirstOrDefault(d => d.Name == vm.Department);
                var teacher = new Teacher
                {
                    Id = vm.Id,
                    Name = vm.Name,
                    Email = vm.Email,
                    Hash = hp.HashPassword(vm.Password),
                    Phone = vm.Phone ?? "",
                    Age = vm.Age,
                    Gender = vm.Gender,
                    Role = "Teacher",
                    Status = "Active",
                    Qualification = vm.Qualification,
                    Department = department
                };

                db.Teachers.Add(teacher);
                db.SaveChanges();
                Console.WriteLine("Teacher saved successfully");

                TempData["Success"] = "Teacher registered successfully.";
                return RedirectToAction("ManageUsers");
            }
            else
            {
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
                    Hash = hp.HashPassword(vm.Password),
                    Age = vm.Age,
                    Phone = vm.Phone ?? "",
                    Gender = vm.Gender,
                    Role = "Admin",
                    Status = "Active"
                };
                db.Admins.Add(admin);
                db.SaveChanges();
                TempData["Info"] = "Admin registered successfully. Please login.";
                return RedirectToAction("ManageUsers");
            }
            catch (Exception ex)
            {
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

                TempData["Success"] = $"Class '{model.GradeCode}' created successfully."; 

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

        // Get class schedules for this classroom - include both Active and Special schedules
        var schedules = db.ClassSchedules
            .Where(cs => cs.ClassroomId == id)
            .Where(cs => cs.Status == "Active" || cs.Status == "Special")
            .Include(cs => cs.Subject)
            .Include(cs => cs.Teacher)
            .Include(cs => cs.Term)
            .ToList();

        // Get special sessions for the upcoming weeks
        var today = DateOnly.FromDateTime(DateTime.Today);
        var futureDate = today.AddDays(30); // Look ahead 30 days for special sessions
        var specialSessions = db.ClassSessions
            .Where(cs => cs.ClassroomId == id &&
                    !cs.IsCancelled &&
                    cs.SessionDate >= today &&
                    cs.SessionDate <= futureDate &&
                    cs.ClassSchedule.Status == "Special")
            .Include(cs => cs.ClassSchedule)
            .Include(cs => cs.Subject)
            .Include(cs => cs.Teacher)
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

            // Add regular schedules
            Schedules = schedules.Select(s => new ClassScheduleVM
            {
                Id = s.Id,
                DayOfWeek = s.DayOfWeek,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                SubjectName = s.Subject.Name,
                TeacherName = s.Teacher.Name,
                TermName = s.Term.Name,
                Status = s.Status
            }).ToList(),

            EnrolledStudents = classroom.Students.Select(s => new StudentVM
            {
                Id = s.Student.Id,
                Name = s.Student.Name,
                Email = s.Student.Email,
                Grade = s.Student.Grade,
                EnrollmentDate = s.Student.EnrollmentDate
            }).ToList()
        };

        // Add special sessions to the schedules collection
        foreach (var session in specialSessions)
        {
            // Only add if we don't already have this schedule (avoiding duplicates)
            if (!viewModel.Schedules.Any(s => s.Id == session.ClassScheduleId))
            {
                viewModel.Schedules.Add(new ClassScheduleVM
                {
                    Id = session.ClassScheduleId,
                    DayOfWeek = session.SessionDate.DayOfWeek,
                    StartTime = session.ClassSchedule.StartTime,
                    EndTime = session.ClassSchedule.EndTime,
                    SubjectName = session.Subject.Name,
                    TeacherName = session.Teacher.Name,
                    TermName = "Special Session",
                    Status = "Special",
                    SessionDate = session.SessionDate.ToDateTime(TimeOnly.MinValue),
                    IsSpecialSession = true
                });
            }
        }

        return View("~/Views/Admin/Classes/ClassroomDetails.cshtml", viewModel);
    }

    // POST: Admin/UpdateClassroom
    [HttpPost]
    public IActionResult UpdateClassroom(int classroomId, string gradeCode, int academicYear, string status)
    {
        try
        {
            var classroom = db.Classrooms.Find(classroomId);
            if (classroom == null)
            {
                return NotFound();
            }

            // Update properties
            classroom.GradeCode = gradeCode;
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

    [HttpGet]
    public IActionResult GetStudentsByGrade(int? grade = null, string gradeCode = null, bool usePartialView = false)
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
                    }
                }
            }

            if (!grade.HasValue)
            {
                return usePartialView
                    ? PartialView("_StudentList", new List<StudentSelectVM>())
                    : Json(new { error = "Invalid grade", count = 0, students = Array.Empty<object>() });
            }

            var students = db.Students
                .Where(s => s.Grade == grade.Value && s.Status == "Active")
                .ToList();

            if (usePartialView)
            {
                var studentVMs = students.Select(s => new StudentSelectVM
                {
                    Id = s.Id,
                    Name = s.Name,
                    Email = s.Email,
                    Grade = s.Grade,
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

    [HttpGet]
    public IActionResult FilterStudents(int classroomId, int? grade = null, string search = null)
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

    // GET: Admin/AddStudentsToClass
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
                EnrollmentDate = s.EnrollmentDate,
                IsSelected = false
            })
            .ToList();

        // Get list of unique grades for filtering
        var availableGrades = db.Students
            .Where(s => s.Status == "Active")
            .Select(s => s.Grade)
            .Distinct()
            .OrderBy(g => g)
            .ToList();

        var viewModel = new AddStudentsToClassroomVM
        {
            ClassroomId = classroom.Id,
            GradeCode = classroom.GradeCode,
            AcademicYear = classroom.Year.Year,
            CurrentStudentsCount = classroom.Students.Count,
            AvailableStudents = availableStudents,
            AvailableGrades = availableGrades,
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
                ClassScheduleCount = t.ClassSchedules.Count,
            })
            .ToList();

        return View("~/Views/Admin/Term/ViewTerms.cshtml",terms);

    }

    // GET: Admin/AddTerm
    public IActionResult AddTerm()
    {
        var model = new CreateTermVM
        {
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddMonths(6)
        };
        return View("~/Views/Admin/Term/AddTerm.cshtml", model);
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

        return View();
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

        return View("~/Views/Admin/Term/TermDetails.cshtml",viewModel);
    }

    //// Helper method to create a default term if none exists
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

    // POST: Admin/ToggleTermStatus
    [HttpPost]
    public IActionResult ToggleTermStatus(int id)
    {
        try
        {
            var term = db.Terms.Find(id);
            if (term == null)
            {
                TempData["Error"] = "Term not found.";
                return RedirectToAction("ViewTerms");
            }

            db.SaveChanges();

            return RedirectToAction("TermDetails", new { id });
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error updating term status: {ex.Message}";
            return RedirectToAction("TermDetails", new { id });
        }
    }

    // Add to AdminController.cs

    // POST: Admin/UpdateTerm
    [HttpPost]
    public IActionResult UpdateTerm(TermVM model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please check the form for errors.";
            return RedirectToAction("TermDetails", new { id = model.Id });
        }

        try
        {
            var term = db.Terms.Find(model.Id);
            if (term == null)
            {
                TempData["Error"] = "Term not found.";
                return RedirectToAction("ViewTerms");
            }

            // Check if term has schedules - don't allow editing if it does
            bool hasSchedules = db.ClassSchedules.Any(cs => cs.TermId == term.Id);
            if (hasSchedules)
            {
                TempData["Error"] = "Cannot update term that has class schedules.";
                return RedirectToAction("TermDetails", new { id = model.Id });
            }

            // Update term properties
            term.Name = model.Name;
            term.StartDate = DateOnly.FromDateTime(model.StartDate);
            term.EndDate = DateOnly.FromDateTime(model.EndDate);

            db.SaveChanges();

            TempData["Success"] = "Term updated successfully.";
            return RedirectToAction("TermDetails", new { id = model.Id });
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error updating term: {ex.Message}";
            return RedirectToAction("TermDetails", new { id = model.Id });
        }
    }

    // GET: Admin/DeleteTerm/
    public IActionResult DeleteTerm(int id)
    {
        try
        {
            var term = db.Terms
                .Include(t => t.ClassSchedules)
                .FirstOrDefault(t => t.Id == id);

            if (term == null)
            {
                TempData["Error"] = "Term not found.";
                return RedirectToAction("ViewTerms");
            }

            if (term.ClassSchedules.Any())
            {
                TempData["Error"] = "Cannot delete term that has class schedules.";
                return RedirectToAction("TermDetails", new { id });
            }

            var viewModel = new TermVM
            {
                Id = term.Id,
                Name = term.Name,
                StartDate = term.StartDate.ToDateTime(TimeOnly.MinValue),
                EndDate = term.EndDate.ToDateTime(TimeOnly.MinValue),
                ClassScheduleCount = term.ClassSchedules.Count
            };

            return View("~/Views/Admin/Term/DeleteTerm.cshtml", viewModel);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error retrieving term: {ex.Message}";
            return RedirectToAction("ViewTerms");
        }
    }


    //=============================================================================
    // SUBJECT MANAGEMENT
    //=============================================================================

    // GET: Admin/ViewSubject
    public IActionResult ViewSubject(string searchTerm = "")
    {
        try
        {
            searchTerm = searchTerm?.Trim() ?? "";

            // Get departments for dropdowns 
            ViewBag.Departments = db.Departments
                .Select(d => new DepartmentVM
                {
                    DepartmentId = d.DepartmentId,
                    Name = d.Name
                })
                .OrderBy(d => d.Name)
                .ToList();

            // Get subjects , department for data loading
            var subjectsQuery = db.Subjects
                .Include(s => s.Department)
                .AsQueryable();

            // Apply search filter if provided
            if (!string.IsNullOrEmpty(searchTerm))
            {
                subjectsQuery = subjectsQuery.Where(s =>
                    s.Name.Contains(searchTerm));
            }

            // Finalize the query and execute
            var subjects = subjectsQuery
                .Select(s => new SubjectVM
                {
                    SubjectId = s.SubjectId,
                    Name = s.Name,
                    DepartmentId = s.DepartmentId,
                    DepartmentName = s.Department.Name
                })
                .OrderBy(s => s.Name)
                .ToList();

            // Set ViewBag values
            ViewBag.Subjects = subjects;
            ViewBag.SubjectCount = subjects.Count;
            ViewBag.TotalSubjects = db.Subjects.Count();
            ViewBag.SearchTerm = searchTerm;

            // Handle AJAX requests differently
            if (Request.IsAjax())
            {
                return PartialView("~/Views/Shared/_SubjectList.cshtml", subjects);
            }

            // For normal requests, return the full view with a new model for the Add form
            return View("~/Views/Admin/Subject/ViewSubject.cshtml", new SubjectVM());
        }
        catch (Exception ex)
        {
            if (Request.IsAjax())
            {
                // For AJAX requests, return an empty list to the partial
                return PartialView("~/Views/Shared/_SubjectList.cshtml", new List<SubjectVM>());
            }

            // For normal requests, show error message
            TempData["Error"] = $"Error loading subjects: {ex.Message}";
            return View("~/Views/Admin/Subject/ViewSubject.cshtml", new SubjectVM());
        }
    }

    // POST: Admin/AddSubject
    [HttpPost]
    public IActionResult AddSubject(SubjectVM model)
    {
        try
        {

            // Validate department exists
            var departmentExists = db.Departments.Any(d => d.DepartmentId == model.DepartmentId);
            if (!departmentExists)
            {
                TempData["Error"] = "Selected department does not exist";
                return RedirectToAction("ViewSubject");
            }

            // Create new subject
            var subject = new Subject
            {
                Name = model.Name,
                DepartmentId = model.DepartmentId,
            };

            db.Subjects.Add(subject);
            db.SaveChanges();

            TempData["Success"] = $"Subject '{model.Name}' added successfully.";
            return RedirectToAction("ViewSubject");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error adding subject: {ex.Message}";
            return RedirectToAction("ViewSubject");
        }
    }

    // GET: Admin/EditSubject/
    public IActionResult EditSubject(int id)
    {
        try
        {
            // Find subject
            var subject = db.Subjects.Find(id);
            if (subject == null)
            {
                TempData["Error"] = "Subject not found.";
                return RedirectToAction("ViewSubject");
            }

            var model = new SubjectVM
            {
                SubjectId = subject.SubjectId,
                Name = subject.Name,
                DepartmentId = subject.DepartmentId
            };

            // Get departments for dropdown
            ViewBag.Departments = db.Departments
                .OrderBy(d => d.Name)
                .ToList();

            return View("~/Views/Admin/Subject/EditSubject.cshtml", model);
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error retrieving subject: {ex.Message}";
            return RedirectToAction("ViewSubject");
        }
    }

    // POST: Admin/UpdateSubject
    [HttpPost]
    public IActionResult UpdateSubject(SubjectVM model)
    {
        try
        {

            // Find subject
            var subject = db.Subjects.Find(model.SubjectId);
            if (subject == null)
            {
                TempData["Error"] = "Subject not found.";
                return RedirectToAction("ViewSubject");
            }

            // Validate department exists
            var departmentExists = db.Departments.Any(d => d.DepartmentId == model.DepartmentId);
            if (!departmentExists)
            {
                TempData["Error"] = "Selected department does not exist.";
                return RedirectToAction("ViewSubject");
            }

            // Update subject
            subject.Name = model.Name;
            subject.DepartmentId = model.DepartmentId;

            db.SaveChanges();

            TempData["Success"] = $"Subject '{model.Name}' updated successfully.";
            return RedirectToAction("ViewSubject");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error updating subject: {ex.Message}";
            return RedirectToAction("ViewSubject");
        }
    }

    // POST: Admin/DeleteSubject
    [HttpPost]
    public IActionResult DeleteSubject(int id)
    {
        try
        {
            // Find subject
            var subject = db.Subjects.Find(id);

            if (subject == null)
            {
                TempData["Error"] = "Subject not found.";
                return RedirectToAction("ViewSubject");
            }

            db.Subjects.Remove(subject);
            db.SaveChanges();

            TempData["Success"] = "Subject deleting successfully.";
            return RedirectToAction("ViewSubject");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error delete subject: {ex.Message}";
            return RedirectToAction("ViewSubject");
        }
    }

    //// POST: Admin/AddDepartment
    //[HttpPost]
    //public IActionResult AddDepartment(DepartmentVM model)
    //{
    //    if (!ModelState.IsValid)
    //    {
    //        TempData["Error"] = "Please check the form for errors.";
    //        return RedirectToAction("Subject");
    //    }

    //    try
    //    {
    //        // Create new department
    //        var department = new Department
    //        {
    //            Name = model.Name,
    //        };

    //        db.Departments.Add(department);
    //        db.SaveChanges();

    //        TempData["Success"] = $"Department '{model.Name}' added successfully.";
    //        return RedirectToAction("Subject");
    //    }
    //    catch (Exception ex)
    //    {
    //        TempData["Error"] = $"Error adding department: {ex.Message}";
    //        return RedirectToAction("Subject");
    //    }
    //}

    //// POST: Admin/UpdateDepartment
    //[HttpPost]
    //public IActionResult UpdateDepartment(DepartmentVM model)
    //{
    //    if (!ModelState.IsValid)
    //    {
    //        TempData["Error"] = "Please check the form for errors.";
    //        return RedirectToAction("Subject");
    //    }

    //    try
    //    {
    //        // Find department
    //        var department = db.Departments.Find(model.DepartmentId);
    //        if (department == null)
    //        {
    //            TempData["Error"] = "Department not found.";
    //            return RedirectToAction("Subject");
    //        }

    //        // Update department
    //        department.Name = model.Name;

    //        db.SaveChanges();

    //        TempData["Success"] = $"Department '{model.Name}' updated successfully.";
    //        return RedirectToAction("Subject");
    //    }
    //    catch (Exception ex)
    //    {
    //        TempData["Error"] = $"Error updating department: {ex.Message}";
    //        return RedirectToAction("Subject");
    //    }
    //}

    //// POST: Admin/DeleteDepartment
    //[HttpPost]
    //public IActionResult DeleteDepartment(int id)
    //{
    //    try
    //    {
    //        // Find department with subjects
    //        var department = db.Departments
    //            .Include(d => d.Subjects)
    //            .FirstOrDefault(d => d.DepartmentId == id);

    //        if (department == null)
    //        {
    //            TempData["Error"] = "Department not found.";
    //            return RedirectToAction("Subject");
    //        }

    //        // Check if department has subjects
    //        if (department.Subjects.Any())
    //        {
    //            TempData["Error"] = "Cannot delete department that has subjects.";
    //            return RedirectToAction("Subject");
    //        }

    //        // Delete department
    //        db.Departments.Remove(department);
    //        db.SaveChanges();

    //        TempData["Success"] = "Department deleted successfully.";
    //        return RedirectToAction("Subject");
    //    }
    //    catch (Exception ex)
    //    {
    //        TempData["Error"] = $"Error deleting department: {ex.Message}";
    //        return RedirectToAction("Subject");
    //    }
    //}

    //=============================================================================
    // SCHEDULE MANAGEMENT
    //=============================================================================

    // CLASS SCHEDULE VIEWS & ACTIONS

    // GET: Admin/AddClassSchedule
    public IActionResult AddClassSchedule(int? termId = null, int? classroomId = null)
    {
        var viewModel = new CreateClassScheduleVM
        {
            TermId = termId ?? 0,
            ClassroomId = classroomId ?? 0,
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
                    Text = c.GradeCode,
                    Selected = classroomId.HasValue && c.Id == classroomId.Value
                })
                .ToList(),

            AvailableSubjects = db.Subjects
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectId.ToString(),
                    Text = $"{s.Name}"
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
                    PrepareScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/AddClassSchedule.cshtml", model);
                }

                // Use common validation
                if (!ValidateScheduleTiming(model.StartTime, model.EndTime, ModelState))
                {
                    PrepareScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/AddClassSchedule.cshtml", model);
                }

                // Check for schedule conflicts
                if (HasScheduleConflict(model.ClassroomId, model.TeacherId, model.DayOfWeek,
                    model.StartTime, model.EndTime))
                {
                    ModelState.AddModelError("", "There is a scheduling conflict. This time slot is already booked.");
                    PrepareScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/AddClassSchedule.cshtml", model);
                }

                var classSchedule = new ClassSchedule
                {
                    TermId = model.TermId,
                    ClassroomId = model.ClassroomId,
                    SubjectId = model.SubjectId,
                    TeacherId = model.TeacherId,
                    DayOfWeek = model.DayOfWeek,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    Status = "Active"
                };

                db.ClassSchedules.Add(classSchedule);
                db.SaveChanges();

                // Generate sessions logic...
                if (model.GenerateSessions)
                {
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

        PrepareScheduleViewModel(model);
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
                    Text = $"{s.Name}"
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
                // Use common validation
                if (!ValidateScheduleTiming(model.StartTime, model.EndTime, ModelState))
                {
                    PrepareScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/AddUniqueClassSession.cshtml", model);
                }

                // Get the day of week from the session date
                DayOfWeek sessionDayOfWeek = model.SessionDate.DayOfWeek;

                // Find or create a default term to use (required by ClassSchedule)
                var defaultTerm = db.Terms.FirstOrDefault() ?? CreateDefaultTerm();

                // Check for scheduling conflicts on the specific date
                bool hasConflict = CheckSessionConflict(model);
                if (hasConflict)
                {
                    ModelState.AddModelError("", "This class time conflicts with an existing class session on this date.");
                    PrepareScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/AddUniqueClassSession.cshtml", model);
                }

                // Rest of your existing logic...
                var classSchedule = new ClassSchedule
                {
                    TermId = defaultTerm.Id,
                    ClassroomId = model.ClassroomId,
                    SubjectId = model.SubjectId,
                    TeacherId = model.TeacherId,
                    DayOfWeek = sessionDayOfWeek,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    Status = "Special"
                };

                db.ClassSchedules.Add(classSchedule);
                db.SaveChanges();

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

        PrepareScheduleViewModel(model);
        return View("~/Views/Admin/Classes/AddUniqueClassSession.cshtml", model);
    }

    // GET: Admin/EditClassSchedule/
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
                    Text = $"{s.Name}",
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

    // POST: Admin/EditClassSchedule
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

                // Use common validation
                if (!ValidateScheduleTiming(model.StartTime, model.EndTime, ModelState))
                {
                    PrepareScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
                }

                // Check for schedule conflicts
                if (HasScheduleConflict(model.ClassroomId, model.TeacherId, model.DayOfWeek,
                    model.StartTime, model.EndTime, model.Id))
                {
                    ModelState.AddModelError("", "There is a scheduling conflict. This time slot is already booked.");
                    PrepareScheduleViewModel(model);
                    return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
                }

                // Store original values to check if day, start time, or end time changed
                var originalDayOfWeek = schedule.DayOfWeek;
                var originalStartTime = schedule.StartTime;
                var originalEndTime = schedule.EndTime;
                var originalTermId = schedule.TermId;
                var dayChanged = originalDayOfWeek != model.DayOfWeek;
                var timeChanged = originalStartTime != model.StartTime || originalEndTime != model.EndTime;
                var termChanged = originalTermId != model.TermId;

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

                    // Get the term for date calculations if needed
                    Term term = null;
                    if (dayChanged || termChanged)
                    {
                        term = db.Terms.Find(model.TermId);
                        if (term == null)
                        {
                            ModelState.AddModelError("TermId", "Selected term not found.");
                            PrepareScheduleViewModel(model);
                            return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
                        }
                    }

                    foreach (var session in sessions)
                    {
                        // Always update teacher and subject
                        session.SubjectId = model.SubjectId;
                        session.TeacherId = model.TeacherId;

                        // If day of week changed, we need to recalculate the session date
                        if (dayChanged)
                        {
                            // Find the closest date with the new day of week
                            var fromDate = session.SessionDate.ToDateTime(TimeOnly.MinValue);

                            int daysToAdd = ((int)model.DayOfWeek - (int)fromDate.DayOfWeek + 7) % 7;
                            var newDate = daysToAdd == 0 ? fromDate : fromDate.AddDays(daysToAdd);

                            // Make sure it's within the term dates
                            if (newDate >= term.StartDate.ToDateTime(TimeOnly.MinValue) &&
                                newDate <= term.EndDate.ToDateTime(TimeOnly.MinValue))
                            {
                                session.SessionDate = DateOnly.FromDateTime(newDate);
                            }
                            else
                            {
                                // If outside term, mark as cancelled
                                session.IsCancelled = true;
                                session.CancellationReason = "Schedule day changed outside of term dates";
                            }
                        }

                    db.SaveChanges();
                }

                TempData["Success"] = "Class schedule and associated sessions updated successfully.";
                return RedirectToAction("ClassroomDetails", new { id = model.ClassroomId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error updating class schedule: {ex.Message}");
            }
        }

        PrepareScheduleViewModel(model);
        return View("~/Views/Admin/Classes/EditClassSchedule.cshtml", model);
    }

    // Helper method to find the next date with a specific day of week
    private DateTime GetNextDateWithDayOfWeek(DateTime fromDate, DayOfWeek targetDay)
    {
        int daysToAdd = ((int)targetDay - (int)fromDate.DayOfWeek + 7) % 7;
        if (daysToAdd == 0)
            return fromDate;
        return fromDate.AddDays(daysToAdd);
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
    // Universal helper method to prepare view models for all schedule operations
    private void PrepareScheduleViewModel(object model)
    {
        // Get common data that all views need
        var availableTerms = db.Terms
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = t.Name
            })
            .ToList();

        var availableClassrooms = db.Classrooms
            .Where(c => c.Status == "Active")
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.GradeCode
            })
            .ToList();

        var availableSubjects = db.Subjects
            .Select(s => new SelectListItem
            {
                Value = s.SubjectId.ToString(),
                Text = s.Name
            })
            .ToList();

        var availableTeachers = db.Teachers
            .Where(t => t.Status == "Active")
            .Select(t => new SelectListItem
            {
                Value = t.Id,
                Text = t.Name
            })
            .ToList();

        // Set properties based on model type
        switch (model)
        {
            case CreateClassScheduleVM createModel:
                createModel.AvailableTerms = availableTerms.Select(t => new SelectListItem
                {
                    Value = t.Value,
                    Text = t.Text,
                    Selected = t.Value == createModel.TermId.ToString()
                }).ToList();
                createModel.AvailableClassrooms = availableClassrooms.Select(c => new SelectListItem
                {
                    Value = c.Value,
                    Text = c.Text,
                    Selected = c.Value == createModel.ClassroomId.ToString()
                }).ToList();
                createModel.AvailableSubjects = availableSubjects.Select(s => new SelectListItem
                {
                    Value = s.Value,
                    Text = s.Text,
                    Selected = s.Value == createModel.SubjectId.ToString()
                }).ToList();
                createModel.AvailableTeachers = availableTeachers.Select(t => new SelectListItem
                {
                    Value = t.Value,
                    Text = t.Text,
                    Selected = t.Value == createModel.TeacherId
                }).ToList();
                break;

            case EditClassScheduleVM editModel:
                editModel.AvailableTerms = availableTerms.Select(t => new SelectListItem
                {
                    Value = t.Value,
                    Text = t.Text,
                    Selected = t.Value == editModel.TermId.ToString()
                }).ToList();
                editModel.AvailableSubjects = availableSubjects.Select(s => new SelectListItem
                {
                    Value = s.Value,
                    Text = s.Text,
                    Selected = s.Value == editModel.SubjectId.ToString()
                }).ToList();
                editModel.AvailableTeachers = availableTeachers.Select(t => new SelectListItem
                {
                    Value = t.Value,
                    Text = t.Text,
                    Selected = t.Value == editModel.TeacherId
                }).ToList();
                break;

            case CreateUniqueClassSessionVM uniqueModel:
                uniqueModel.AvailableClassrooms = availableClassrooms.Select(c => new SelectListItem
                {
                    Value = c.Value,
                    Text = c.Text,
                    Selected = c.Value == uniqueModel.ClassroomId.ToString()
                }).ToList();
                uniqueModel.AvailableSubjects = availableSubjects.Select(s => new SelectListItem
                {
                    Value = s.Value,
                    Text = s.Text,
                    Selected = s.Value == uniqueModel.SubjectId.ToString()
                }).ToList();
                uniqueModel.AvailableTeachers = availableTeachers.Select(t => new SelectListItem
                {
                    Value = t.Value,
                    Text = t.Text,
                    Selected = t.Value == uniqueModel.TeacherId
                }).ToList();
                break;
        }
    }

    // Common validation method for schedule time constraints
    private bool ValidateScheduleTiming(TimeSpan startTime, TimeSpan endTime, ModelStateDictionary modelState)
    {
        bool isValid = true;

        // Validate start time (must start at or after 8:00)
        if (startTime < new TimeSpan(8, 0, 0))
        {
            modelState.AddModelError("", "Schedule must start at or after 8:00 AM.");
            isValid = false;
        }

        // Validate end time (must end by 18:00)
        if (endTime > new TimeSpan(18, 0, 0))
        {
            modelState.AddModelError("", "Schedule must end by 6:00 PM (18:00).");
            isValid = false;
        }

        // Validate schedule duration (must be more than 30 minutes)
        TimeSpan duration = endTime - startTime;
        if (duration.TotalMinutes <= 30)
        {
            modelState.AddModelError("", "Schedule duration must be more than 30 minutes.");
            isValid = false;
        }

        return isValid;
    }

    // GET: Admin/GetTimetableForWeek
    [HttpGet]
    public IActionResult GetTimetableForWeek(int classroomId, string weekStartDate)
    {
        try
        {
            // Get week range
            var (startDate, endDate) = hp.GetWeekRange(weekStartDate);

            // Get timetable data
            var schedules = hp.GetTimetableData("admin", classroomId.ToString(), startDate, endDate);

            // Set the week start date for the view to use
            ViewBag.CurrentDisplayDate = startDate;

            return PartialView("_TimeTablePartial", schedules);
        }
        catch (Exception ex)
        {
            // Log the full exception details
            Console.WriteLine($"Error in GetTimetableForWeek: {ex}");

            // Return a user-friendly error message
            return PartialView("_ErrorPartial", $"Error loading timetable: {ex.Message}");
        }
    }

    // GET: Admin/GetClassroomSchedulesForWeek
    [HttpGet]
    public IActionResult GetClassroomSchedulesForWeek(int classroomId, string weekStartDate)
    {
        try
        {
            // Parse the week start date
            DateTime startDate;
            if (!DateTime.TryParse(weekStartDate, out startDate))
            {
                startDate = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek); // Default to current week's Sunday
            }

            // Calculate week end date
            DateTime endDate = startDate.AddDays(6); // Saturday
            DateOnly startDateOnly = DateOnly.FromDateTime(startDate);
            DateOnly endDateOnly = DateOnly.FromDateTime(endDate);

            // Get regular schedules
            var schedules = db.ClassSchedules
                .Where(cs => cs.ClassroomId == classroomId)
                .Where(cs => cs.Status == "Active")
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .Include(cs => cs.Term)
                .ToList();

            // Get special sessions for this week only
            var specialSessions = db.ClassSessions
                .Where(cs => cs.ClassroomId == classroomId &&
                        !cs.IsCancelled &&
                        cs.SessionDate >= startDateOnly &&
                        cs.SessionDate <= endDateOnly &&
                        cs.ClassSchedule.Status == "Special")
                .Include(cs => cs.ClassSchedule)
                .Include(cs => cs.Subject)
                .Include(cs => cs.Teacher)
                .ToList();

            // Create view model list
            var scheduleVMs = schedules.Select(s => new ClassScheduleVM
            {
                Id = s.Id,
                DayOfWeek = s.DayOfWeek,
                StartTime = s.StartTime,
                EndTime = s.EndTime,
                SubjectName = s.Subject.Name,
                TeacherName = s.Teacher.Name,
                TermName = s.Term.Name,
                Status = s.Status
            }).ToList();

            // Add special sessions
            foreach (var session in specialSessions)
            {
                scheduleVMs.Add(new ClassScheduleVM
                {
                    Id = session.ClassScheduleId,
                    DayOfWeek = session.SessionDate.DayOfWeek,
                    StartTime = session.ClassSchedule.StartTime,
                    EndTime = session.ClassSchedule.EndTime,
                    SubjectName = session.Subject.Name,
                    TeacherName = session.Teacher.Name,
                    TermName = "Special Session",
                    Status = "Special",
                    SessionDate = session.SessionDate.ToDateTime(TimeOnly.MinValue),
                    IsSpecialSession = true
                });
            }

            var orderedSchedules = scheduleVMs
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.StartTime);

            // Get the days of week array for the view
            var daysOfWeek = new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
            ViewBag.DaysOfWeek = daysOfWeek;

            return PartialView("_ScheduleDetailsPartial", orderedSchedules);
        }
        catch (Exception ex)
        {
            // Return an error message
            return Content($"<tr><td colspan='6' class='text-danger'>Error loading schedules: {ex.Message}</td></tr>");
        }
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

    //=============================================================================
    // SESSION MANAGEMENT
    //=============================================================================

    // POST: Admin/CancelSession
    [HttpPost]
    public IActionResult CancelSession(ManageSessionVM model)
    {
        try
        {
            // Find the session with related schedule information
            var session = db.ClassSessions
                .Include(cs => cs.ClassSchedule)
                .FirstOrDefault(cs => cs.Id == model.SessionId);

            if (session == null)
            {
                TempData["Error"] = "Session not found.";
                return RedirectToAction("ViewSessions");
            }

            // Get the schedule ID before making changes
            int scheduleId = session.ClassScheduleId;

            // Update cancellation fields for this session
            session.IsCancelled = true;
            session.CancellationReason = string.IsNullOrWhiteSpace(model.CancellationReason)
                ? "Session cancelled by administrator"
                : model.CancellationReason.Trim();

            db.SaveChanges();

            // After cancelling this session, check if there are any remaining active sessions for this schedule
            bool hasRemainingActiveSessions = db.ClassSessions
                .Any(cs => cs.ClassScheduleId == scheduleId && !cs.IsCancelled);

            // If no active sessions remain, deactivate the schedule
            if (!hasRemainingActiveSessions)
            {
                var schedule = db.ClassSchedules.Find(scheduleId);
                if (schedule != null)
                {
                    schedule.Status = "Inactive";
                    db.SaveChanges();

                    TempData["Success"] = "Class session cancelled successfully. The schedule has been deactivated as there are no remaining active sessions.";
                    return RedirectToAction("ViewSessions", new { termId = schedule.TermId });
                }
            }

            TempData["Success"] = "Class session cancelled successfully.";
            return RedirectToAction("ViewSessions");
        }
        catch (Exception ex)
        {
            TempData["Error"] = $"Error cancelling session: {ex.Message}";
            return RedirectToAction("ManageSession", new { id = model.SessionId });
        }
    }

    // Session

    // GET: Admin/ManageSession/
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
            return RedirectToAction("ViewSessions");
        }

        // Pass the term ID for use in navigation
        ViewBag.TermId = session.ClassSchedule.TermId;

        // Get only active subjects for the dropdown
        ViewBag.ActiveSubjects = db.Subjects
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .ToList();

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
            CancellationReason = session.CancellationReason
        };

        return View("~/Views/Admin/Session/ManageSession.cshtml", viewModel);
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
            ViewBag.ClassroomId = classroomId ?? 0;
            ViewBag.SubjectId = subjectId ?? 0; //make defeault is all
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