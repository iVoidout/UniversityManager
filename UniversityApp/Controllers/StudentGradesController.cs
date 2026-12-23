using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]public class StudentGradesController : Controller
{
    private readonly UniversityRepository _repository;
    public StudentGradesController(UniversityRepository repository) => _repository = repository;

    public async Task<IActionResult> Index(string? studentId)
    {
        var page = new StudentGradesPage { StudentId = studentId?.Trim() };
        if (!string.IsNullOrEmpty(page.StudentId))
        {
            if (page.StudentId.Length != 10) page.ErrorMessage = "Enter a 10 character student ID.";
            else
            {
                try { await _repository.LoadStudentGradesAsync(page); }
                catch (SqlException ex)
                {
                    page.ErrorMessage = ex.Number == 50025 ? "Student does not exist."
                        : $"Grades could not be loaded (SQL error {ex.Number}).";
                }
            }
        }
        return View(page);
    }
}
