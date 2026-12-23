using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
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

        if (model.ErrorMessage is null && !string.IsNullOrWhiteSpace(model.StudentId))
        {
            try
            {
                model.Window = (await _repository.GetEnrollmentWindowsAsync(
                    model.StudentId, model.SelectedSemesterId)).FirstOrDefault();
            }
            catch (SqlException)
            {
                model.ErrorMessage = "Enrollment dates could not be loaded. Confirm the enrollment windows SQL script has been applied.";
            }
        }

        try
        {
            model.Offerings = await _repository.GetAllAsync(
                string.IsNullOrWhiteSpace(model.SelectedSemesterId) ? null : model.SelectedSemesterId);
        }
        catch (SqlException)
        {
            model.ErrorMessage ??= "Course offerings could not be loaded.";
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Enroll(string? studentId, string? offeringId, string? semesterId) =>
        ChangeEnrollmentAsync(studentId, offeringId, semesterId, false);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Withdraw(string? studentId, string? offeringId, string? semesterId) =>
        ChangeEnrollmentAsync(studentId, offeringId, semesterId, true);

    private async Task<IActionResult> ChangeEnrollmentAsync(
        string? studentId, string? offeringId, string? semesterId, bool withdraw)
    {
        studentId = studentId?.Trim();
        offeringId = offeringId?.Trim();
        if (string.IsNullOrEmpty(studentId) || studentId.Length > 10 ||
            string.IsNullOrEmpty(offeringId) || offeringId.Length > 11 ||
            (!string.IsNullOrEmpty(semesterId) && semesterId.Length != 4))
        {
            TempData["EnrollmentError"] = "Enter a valid student and offering.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            if (withdraw)
                await _repository.WithdrawStudentAsync(studentId, offeringId);
            else
                await _repository.EnrollStudentAsync(studentId, offeringId);
            TempData["EnrollmentSuccess"] = withdraw
                ? "Student withdrawn successfully."
                : "Student enrolled successfully.";
        }
        catch (SqlException ex)
        {
            TempData["EnrollmentError"] = ex.Number switch
            {
                50025 => "Student does not exist.",
                50026 => "Course offering does not exist.",
                50027 => "Course offering is full.",
                50028 => "Student is already enrolled in this course this semester.",
                50029 => "Student has already passed this course.",
                50030 => "Student has not passed all prerequisite courses.",
                50031 => "Enrollment would exceed the 20-credit semester limit.",
                50032 => "Schedule conflicts with another enrolled course.",
                50046 => "The student's department does not have access to this course.",
                50048 => "The department's enrollment window is closed or has not been set.",
                50049 => "The department's withdrawal period is closed or has not been set.",
                50041 => "Enrollment does not exist.",
                _ => "A database error occurred while updating the enrollment."
            };
        }
        return RedirectToAction(nameof(Index), new { studentId, semesterId });
    }
}
