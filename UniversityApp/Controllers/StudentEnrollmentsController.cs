using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

public class StudentEnrollmentsController : Controller
{
    private readonly UniversityRepository _repository;

    public StudentEnrollmentsController(UniversityRepository repository)
    {
        _repository = repository;
    }

    public async Task<IActionResult> Index(
        string? studentId,
        string? semesterId)
    {
        var model = new StudentEnrollmentsViewModel
        {
            StudentId = studentId?.Trim() ?? "",
            SelectedSemesterId = semesterId ?? ""
        };

        try
        {
            // Load available semesters.
            model.Semesters = await _repository.GetSemestersAsync();

            // Default to the current semester.
            if (string.IsNullOrWhiteSpace(semesterId))
            {
                var currentSemester = model.Semesters
                    .FirstOrDefault(s => s.IsCurrent);

                if (currentSemester != null)
                {
                    model.SelectedSemesterId = currentSemester.SemesterId;
                }
            }

            // Only search when a student ID was entered.
            if (!string.IsNullOrWhiteSpace(model.StudentId))
            {
                if (string.IsNullOrWhiteSpace(model.SelectedSemesterId))
                {
                    model.ErrorMessage = "No semester selected and no current semester is set.";
                }
                else
                {
                    model.Enrollments =
                        await _repository.GetStudentEnrollmentsAsync(
                            model.StudentId,
                            model.SelectedSemesterId);
                }
            }
        }
        catch (SqlException ex)
        {
            model.ErrorMessage = ex.Number switch
            {
                50025 => "Student does not exist.",
                50041 => "Semester does not exist.",
                50006 => "No current semester is set.",
                _ => "A database error occurred while loading enrollments."
            };
        }

        return View(model);
    }
}