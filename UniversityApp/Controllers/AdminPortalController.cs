using Microsoft.AspNetCore.Mvc;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
namespace UniversityApp.Controllers;
using Microsoft.AspNetCore.Identity;

[Authorize(Roles = "Admin")]
public class AdminPortalController : Controller
{
    private readonly UniversityRepository _repository;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminPortalController(UniversityRepository repository,UserManager<ApplicationUser> userManager)
    {
        _repository = repository;
        _userManager = userManager;
    }
    
    public IActionResult Index() => View(PortalPages.Create("Admin", "dashboard"));

    [HttpGet("/logs")]
    public async Task<IActionResult> Logs(string? tableName, string? logAction, int page = 1)
    {
        tableName = string.IsNullOrWhiteSpace(tableName) ? null : tableName.Trim();
        logAction = string.IsNullOrWhiteSpace(logAction) ? null : logAction.Trim().ToUpperInvariant();
        if (logAction is not null && logAction is not ("INSERT" or "UPDATE" or "DELETE")) return BadRequest();
        var model = await _repository.GetDatabaseLogsAsync(tableName, logAction, page);
        model.Tables = await _repository.GetLogTableOptionsAsync();
        return View(model);
    }

    [HttpPost("/logs/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteLog(long logId, string? tableName, string? logAction, int page = 1)
    {
        if (logId <= 0) return BadRequest();
        try
        {
            var deleted = await _repository.DeleteDatabaseLogAsync(logId);
            TempData[deleted ? "LogSuccess" : "LogError"] = deleted
                ? "Log entry deleted."
                : "That log entry no longer exists.";
        }
        catch (SqlException)
        {
            TempData["LogError"] = "The log entry could not be deleted.";
        }
        return RedirectToAction(nameof(Logs), new { tableName, logAction, page });
    }

    [HttpGet]
    public async Task<IActionResult> Departments(string? search, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 100) return BadRequest();
        return View(await _repository.GetDepartmentManagementAsync(search, page));
    }

    [HttpGet]
    public async Task<IActionResult> Department(int? id)
    {
        var form = id.HasValue ? await _repository.GetDepartmentFormAsync(id.Value) : new DepartmentForm();
        if (form is null) return NotFound();
        await LoadDepartmentHeadOptionsAsync(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Department(DepartmentForm form)
    {
        if (string.IsNullOrWhiteSpace(form.Name))
            ModelState.AddModelError(nameof(form.Name), "Department name is required.");
        if (ModelState.IsValid)
        {
            try
            {
                int? previousHeadId = null;

                if (form.DepartmentId.HasValue)
                {
                    var currentDepartment =
                        await _repository.GetDepartmentFormAsync(form.DepartmentId.Value);

                    if (currentDepartment == null)
                        return NotFound();

                    previousHeadId = currentDepartment.HeadId;

                    // Use the actual database value, not the posted hidden field.
                    form.CurrentHeadId = previousHeadId;
                }

                await _repository.SaveDepartmentAsync(form);

                if (form.DepartmentId.HasValue && previousHeadId != form.HeadId)
                {
                    var errors = new List<string>();

                    if (previousHeadId.HasValue)
                    {
                        var error = await SyncDepartmentHeadAccountAsync(previousHeadId.Value);

                        if (error != null)
                            errors.Add($"Previous head: {error}");
                    }

                    if (form.HeadId.HasValue)
                    {
                        var error = await SyncDepartmentHeadAccountAsync(form.HeadId.Value);

                        if (error != null)
                            errors.Add($"New head: {error}");
                    }

                    if (errors.Count > 0)
                    {
                        TempData["DepartmentWarning"] =
                            "Department saved, but Identity synchronization had problems: " +
                            string.Join(" | ", errors);
                    }
                    else
                    {
                        TempData["DepartmentSuccess"] =
                            "Department and department-head account permissions updated successfully.";
                    }
                }
                else
                {
                    TempData["DepartmentSuccess"] =
                        form.DepartmentId.HasValue ? "Department updated." : "Department created.";
                }

                return RedirectToAction(nameof(Departments));
            }
            catch (SqlException ex)
            {
                ModelState.AddModelError("", ex.Number switch
                {
                    50130 => "Department name is required.",
                    50131 => "Required credits must be positive.",
                    50132 or 2601 or 2627 => "Department name already exists.",
                    50133 => "Department not found.",
                    50134 => "Select a staff member from this department.",
                    50135 => "Choose an academic role for the previous head.",
                    50136 => "The previous head must already be an instructor to receive the Instructor role.",
                    50137 => "The selected staff member already heads another department.",
                    50138 => "The department head changed. Review the current assignment and try again.",
                    _ => $"Department could not be saved (SQL error {ex.Number})."
                });
            }
        }
        ModelState.Remove(nameof(form.CurrentHeadId));
        await LoadDepartmentHeadOptionsAsync(form);
        return View(form);
    }

    private async Task<string?> SyncDepartmentHeadAccountAsync(int staffId)
    {
        var staff = await _repository.GetStaffRecordAsync(staffId);

        if (staff == null)
            return "Staff record could not be found.";

        var user = await _userManager.FindByNameAsync(staffId.ToString());

        if (user != null && user.StaffId != staffId)
            return "The account is incorrectly linked.";

        // Former department heads who become ordinary staff lose their accounts.
        if (staff.RoleId == 3)
        {
            if (user == null)
                return null;

            var deleteResult = await _userManager.DeleteAsync(user);

            return deleteResult.Succeeded
                ? null
                : string.Join("; ", deleteResult.Errors.Select(e => e.Description));
        }

        if (staff.RoleId is not (1 or 2))
            return "Invalid academic staff role.";

        bool createdAccount = false;

        if (user == null)
        {
            if (string.IsNullOrWhiteSpace(staff.NationalId))
                return "The staff member has no National ID.";

            user = new ApplicationUser
            {
                UserName = staffId.ToString(),
                StaffId = staffId
            };

            var createResult = await _userManager.CreateAsync(
                user,
                staff.NationalId.Trim());

            if (!createResult.Succeeded)
                return string.Join("; ", createResult.Errors.Select(e => e.Description));

            createdAccount = true;
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        var desiredRoles = new HashSet<string>();

        if (staff.RoleId == 2)
            desiredRoles.Add("Admin");

        if (staff.RoleId == 1 || staff.IsInstructor)
            desiredRoles.Add("Instructor");

        foreach (var role in new[] { "Admin", "Instructor" })
        {
            bool currentlyHasRole = currentRoles.Contains(role);
            bool shouldHaveRole = desiredRoles.Contains(role);

            if (currentlyHasRole && !shouldHaveRole)
            {
                var result = await _userManager.RemoveFromRoleAsync(user, role);

                if (!result.Succeeded)
                {
                    if (createdAccount)
                        await _userManager.DeleteAsync(user);

                    return string.Join("; ", result.Errors.Select(e => e.Description));
                }
            }
            else if (!currentlyHasRole && shouldHaveRole)
            {
                var result = await _userManager.AddToRoleAsync(user, role);

                if (!result.Succeeded)
                {
                    if (createdAccount)
                        await _userManager.DeleteAsync(user);

                    return string.Join("; ", result.Errors.Select(e => e.Description));
                }
            }
        }

        return null;
    }
    private async Task LoadDepartmentHeadOptionsAsync(DepartmentForm form)
    {
        if (form.DepartmentId is not int id) return;
        var current = await _repository.GetDepartmentFormAsync(id);
        form.CurrentHeadId = current?.HeadId;
        form.CurrentHeadIsInstructor = current?.CurrentHeadIsInstructor ?? false;
        form.HeadOptions = await _repository.GetDepartmentHeadOptionsAsync(id);
        form.PreviousHeadRoles = (await _repository.GetStaffRolesAsync())
            .Where(r => r.Id == 3 || (r.Id == 1 && form.CurrentHeadIsInstructor)).ToList();
    }

    [HttpGet]
    public async Task<IActionResult> Semesters() => View(await _repository.GetSemesterManagementAsync());

    [HttpGet]
    public async Task<IActionResult> Semester(string? id)
    {
        if (id is not null && id.Trim().Length != 4) return BadRequest();
        var form = id is null ? new SemesterForm { IsNew = true } : await _repository.GetSemesterFormAsync(id.Trim());
        if (form is null) return NotFound();
        form.Types = await _repository.GetSemesterTypesAsync();
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Semester(SemesterForm form)
    {
        if (form.StartDate >= form.EndDate)
            ModelState.AddModelError(nameof(form.EndDate), "End date must be after the start date.");
        if (ModelState.IsValid)
        {
            try
            {
                await _repository.SaveSemesterAsync(form);
                TempData["SemesterSuccess"] = form.IsNew ? "Semester created." : "Semester updated.";
                return RedirectToAction(nameof(Semesters));
            }
            catch (SqlException ex)
            {
                ModelState.AddModelError("", ex.Number switch
                {
                    50120 => "Semester ID must contain four characters.",
                    50121 => "End date must be after the start date.",
                    50122 => "Select an existing semester type.",
                    50123 or 2627 or 2601 => "This semester ID already exists.",
                    50124 => "Semester not found.",
                    _ => $"Semester could not be saved (SQL error {ex.Number})."
                });
            }
        }
        form.Types = await _repository.GetSemesterTypesAsync();
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCurrentSemester(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Trim().Length != 4) return BadRequest();
        try
        {
            await _repository.SetCurrentSemesterAsync(id.Trim());
            TempData["SemesterSuccess"] = "Current semester updated.";
        }
        catch (SqlException ex)
        {
            TempData["SemesterError"] = ex.Number switch
            {
                50124 => "Semester not found.",
                2812 => "The current-semester procedure is missing. Run SQL Database/Semester Management.sql in the db_University database.",
                _ => $"Current semester could not be updated (SQL error {ex.Number})."
            };
        }
        return RedirectToAction(nameof(Semesters));
    }

    [HttpGet]
    public async Task<IActionResult> Courses(string? search, int page = 1, int? usedCourseId = null)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 150) return BadRequest();
        if (usedCourseId.HasValue)
        {
            try { ViewData["CourseUsage"] = await _repository.GetCourseUsageAsync(usedCourseId.Value); }
            catch (SqlException) { }
        }
        return View(await _repository.GetCourseCatalogAsync(search, page));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCourse(int id)
    {
        try
        {
            await _repository.DeleteCourseAsync(id);
            TempData["CourseSuccess"] = "Course deleted.";
        }
        catch (SqlException ex)
        {
            TempData["CourseError"] = ex.Number switch
            {
                50107 => "Course not found.",
                50108 or 547 => "This course is in use and cannot be deleted.",
                _ => "The course could not be deleted."
            };
            if (ex.Number is 50108 or 547)
                return RedirectToAction(nameof(Courses), new { usedCourseId = id });
        }
        return RedirectToAction(nameof(Courses));
    }

    [HttpGet]
    public async Task<IActionResult> Course(int? id)
    {
        var form = id.HasValue ? await _repository.GetCourseAsync(id.Value) : new CourseEditForm();
        if (form is null) return NotFound();
        if (id.HasValue) form.PrerequisiteIds = await _repository.GetPrerequisiteIdsAsync(id.Value);
        await LoadCourseOptionsAsync(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Course(CourseEditForm form)
    {
        if (string.IsNullOrWhiteSpace(form.Title))
            ModelState.AddModelError(nameof(form.Title), "Course title is required.");
        if (ModelState.IsValid)
        {
            try
            {
                await _repository.SaveCourseAsync(form);
                TempData["CourseSuccess"] = form.CourseId.HasValue ? "Course updated." : "Course created.";
                return RedirectToAction(nameof(Courses));
            }
            catch (SqlException ex)
            {
                ModelState.AddModelError("", ex.Number switch
                {
                    50101 => "Select an existing course type.",
                    50102 => "Select an existing department.",
                    50103 => "Course not found.",
                    50100 => "Enter a course title and valid credits.",
                    50104 => "Prerequisites must be different courses of the same type and department.",
                    50105 => "Other courses use this course as a prerequisite. Their type and department must match.",
                    50106 => "These prerequisites would create a cycle.",
                    _ => "The course could not be saved."
                });
            }
        }
        await LoadCourseOptionsAsync(form);
        return View(form);
    }

    private async Task LoadCourseOptionsAsync(CourseEditForm form)
    {
        form.Types = await _repository.GetCourseTypesAsync();
        form.Departments = await _repository.GetDepartmentsAsync();
        form.PrerequisiteOptions = await _repository.GetPrerequisiteOptionsAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Curriculum(int? departmentId, string? search, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 150) return BadRequest();
        var model = await _repository.GetCurriculumAsync(departmentId, search, page);
        model.Departments = await _repository.GetDepartmentsAsync();
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> DepartmentCurriculum(int? departmentId, string? search, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 150) return BadRequest();
        var model = await _repository.GetCurriculumAsync(departmentId, search, page, assignedOnly: true);
        model.Departments = await _repository.GetDepartmentsAsync();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeCurriculum(int departmentId, int courseId, bool? add, string? search, int page = 1)
    {
        if (!ModelState.IsValid || add is null) return BadRequest();
        try
        {
            await _repository.ChangeCurriculumAsync(departmentId, courseId, add.Value);
            TempData["CurriculumSuccess"] = add.Value ? "Course added to curriculum." : "Course removed from curriculum.";
        }
        catch (SqlException ex)
        {
            TempData["CurriculumError"] = ex.Number switch
            {
                50004 => "Department does not exist.",
                50011 => "Course does not exist or is already assigned.",
                50046 => "Course is not assigned to this department.",
                50110 => "Course is already assigned to this department.",
                50111 => "Course is not assigned to this department.",
                2812 or 208 => "The curriculum database procedures are missing. Run Department Curriculum.sql.",
                _ => $"The curriculum could not be updated (SQL error {ex.Number})."
            };
        }
        return RedirectToAction(nameof(Curriculum), new { departmentId, search, page });
    }
}
