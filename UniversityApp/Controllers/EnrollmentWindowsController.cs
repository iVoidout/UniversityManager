using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class EnrollmentWindowsController : Controller
{
    private readonly UniversityRepository _repository;
    public EnrollmentWindowsController(UniversityRepository repository) => _repository = repository;

    [HttpGet]
    public async Task<IActionResult> Index(int? departmentId, string? semesterId)
    {
        var page = new EnrollmentWindowPage { DepartmentId = departmentId, SemesterId = semesterId };
        await LoadAsync(page);
        page.SemesterId ??= page.Semesters.FirstOrDefault(s => s.IsCurrent)?.SemesterId.Trim();
        var existing = page.Windows.FirstOrDefault(w =>
            departmentId.HasValue && w.DepartmentId == departmentId && w.SemesterId == page.SemesterId);
        if (existing is not null)
        {
            page.StartUtc = existing.StartUtc;
            page.EndUtc = existing.EndUtc;
        }
        return View(page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(EnrollmentWindowPage page)
    {
        if (page.DepartmentId < 0)
            ModelState.AddModelError(nameof(page.DepartmentId), "Select a department or all departments.");
        if (page.StartUtc >= page.EndUtc)
            ModelState.AddModelError("", "Enrollment must end after it starts.");
        if (ModelState.IsValid)
        {
            try
            {
                await _repository.SaveEnrollmentWindowAsync(page);
                TempData["WindowSuccess"] = "Enrollment window saved.";
                return RedirectToAction(nameof(Index));
            }
            catch (SqlException ex)
            {
                page.ErrorMessage = $"The window could not be saved (SQL error {ex.Number}). Check the department, semester and database availability.";
            }
        }
        await LoadAsync(page);
        return View(page);
    }

    private async Task LoadAsync(EnrollmentWindowPage page)
    {
        try
        {
            page.Departments = await _repository.GetDepartmentsAsync();
            page.Semesters = await _repository.GetSemestersAsync();
            page.Windows = await _repository.GetEnrollmentWindowsAsync();
        }
        catch (SqlException ex)
        {
            page.ErrorMessage ??= $"Enrollment windows could not be loaded (SQL error {ex.Number}). Confirm the database migration has been applied.";
        }
    }
}
