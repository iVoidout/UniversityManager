using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class StudentsController : Controller
{
    private readonly UniversityRepository _repository;
    private readonly ILogger<StudentsController> _logger;

    public StudentsController(UniversityRepository repository, ILogger<StudentsController> logger)
    {
        _repository = repository;
        _logger = logger;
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
                TempData["RegistrationSuccess"] = $"Student registered successfully. ID: {studentId}";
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
