using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class StudentsController : Controller
{
    [HttpGet]
    public async Task<IActionResult> Records(string? search, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 10) return BadRequest("Enter at most 10 characters.");
        var result = await _repository.GetStudentAccountsAsync(search, page, newestFirst: true);
        ViewData["Search"] = search;
        ViewData["Page"] = result.Page;
        ViewData["Total"] = result.Total;
        return View("~/Views/StudentRecords/Index.cshtml", result.Students);
    }

    [HttpGet]
    public async Task<IActionResult> EditRecord(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length != 10) return NotFound();
        var form = await _repository.GetStudentRecordAsync(id);
        if (form is null) return NotFound();
        await LoadRecordOptionsAsync(form);
        return View("~/Views/StudentRecords/Edit.cshtml", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRecord(StudentEditForm form)
    {
        if (string.IsNullOrWhiteSpace(form.StudentId) || form.StudentId.Length != 10) return BadRequest();
        if (form.BirthDate?.Date > DateTime.Today)
            ModelState.AddModelError(nameof(form.BirthDate), "Birth date cannot be in the future.");
        if (ModelState.IsValid)
        {
            try
            {
                await _repository.UpdateStudentRecordAsync(form);
                TempData["RecordSuccess"] = "Student information updated.";
                return RedirectToAction(nameof(Records));
            }
            catch (SqlException ex)
            {
                form.ErrorMessage = ex.Number switch
                {
                    50025 => "Student does not exist.",
                    50051 => "First and last names are required.",
                    50003 => "Select a valid gender.",
                    50052 => "Birth date cannot be in the future.",
                    50004 => "Department does not exist.",
                    50005 => "Entry semester does not exist.",
                    50007 => "Student status does not exist.",
                    _ => "The record could not be saved."
                };
            }
        }
        var existing = await _repository.GetStudentRecordAsync(form.StudentId);
        if (existing is null) return NotFound();
        form.NationalId = existing.NationalId;
        await LoadRecordOptionsAsync(form);
        return View("~/Views/StudentRecords/Edit.cshtml", form);
    }

    private async Task LoadRecordOptionsAsync(StudentEditForm form)
    {
        form.Departments = await _repository.GetDepartmentsAsync();
        form.Statuses = await _repository.GetStudentStatusesAsync();
        form.Semesters = await _repository.GetSemestersAsync();
    }

    private readonly UniversityRepository _repository;
    private readonly ILogger<StudentsController> _logger;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentsController(UniversityRepository repository, ILogger<StudentsController> logger,  UserManager<ApplicationUser> userManager)
    {
        _repository = repository;
        _logger = logger;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var model = new StudentRegistrationViewModel();
        if (await LoadOptionsAsync(model))
        {
            model.EntrySemesterId = model.Semesters.FirstOrDefault(s => s.IsCurrent)?.SemesterId;
            model.StatusId = model.Statuses.FirstOrDefault(s => s.Id == 1)?.Id;
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(StudentRegistrationViewModel model)
    {
        if (model.BirthDate?.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.BirthDate), "Birth date cannot be in the future.");

        if (ModelState.IsValid)
        {
            try
            {
                var studentId = await _repository.RegisterStudentAsync(model);

                var user = new ApplicationUser
                {
                    UserName = studentId,
                    StudentId = studentId
                };

                var result = await _userManager.CreateAsync(user, model.NationalId);

                if (!result.Succeeded)
                {
                    var errors = string.Join("; ", result.Errors.Select(e => e.Description));

                    _logger.LogError(
                        "Student {StudentId} was registered, but Identity account creation failed: {Errors}",
                        studentId,
                        errors);

                    TempData["RegistrationError"] =
                        $"Student {studentId} was registered, but their login account could not be created: {errors}";

                    return RedirectToAction(nameof(Register));
                }

                var roleResult = await _userManager.AddToRoleAsync(user, "Student");

                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));

                    _logger.LogError(
                        "Identity account for student {StudentId} was created, but role assignment failed: {Errors}",
                        studentId,
                        errors);

                    TempData["RegistrationError"] =
                        $"Student {studentId} was registered and an account was created, but the Student role could not be assigned: {errors}";

                    return RedirectToAction(nameof(Register));
                }

                TempData["RegistrationSuccess"] =
                    $"Student registered. Username: {studentId}. Password: {model.NationalId}";

                return RedirectToAction(nameof(Register));
            }
            catch (SqlException ex)
            {
                model.ErrorMessage = ex.Number switch
                {
                    50001 => "The generated student ID already exists.",
                    50002 => "This national ID is already registered.",
                    50003 => "Select a valid gender.",
                    50004 => "The selected department does not exist.",
                    50005 => "The selected entry semester does not exist.",
                    50006 => "No current semester is set.",
                    50007 => "The selected student status does not exist.",
                    50008 => "The student ID sequence limit has been reached.",
                    _ => "A database error occurred while registering the student."
                };
                _logger.LogWarning("Student registration failed with SQL error {Number}.", ex.Number);
            }
        }

        await LoadOptionsAsync(model);
        return View(model);
    }

    private async Task<bool> LoadOptionsAsync(StudentRegistrationViewModel model)
    {
        try
        {
            model.Semesters = await _repository.GetSemestersAsync();
            model.Departments = await _repository.GetDepartmentsAsync();
            model.Statuses = await _repository.GetStudentStatusesAsync();
            return true;
        }
        catch (SqlException ex)
        {
            _logger.LogWarning("Registration options could not be loaded. SQL error {Number}.", ex.Number);
            model.ErrorMessage ??= "Registration options could not be loaded. Please try again.";
            return false;
        }
    }
}
