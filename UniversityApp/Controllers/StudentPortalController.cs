using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

[Authorize(Roles = "Student")]
public class StudentPortalController : Controller
{
    private readonly UniversityRepository _repository;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentPortalController(
        UniversityRepository repository,
        UserManager<ApplicationUser> userManager)
    {
        _repository = repository;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string page = "dashboard", string? semesterId = null)
    {
        var model = PortalPages.Create("Student", page);
        if (model is null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        if (user is null || string.IsNullOrWhiteSpace(user.StudentId)) return Forbid();
        var studentId = user.StudentId.Trim();
        try
        {
            if (page is "information" or "dashboard")
            {
                model.Information = await _repository.GetStudentInformationAsync(studentId);
                if (model.Information is null)
                    model.StudentDataError = "Your student record could not be found.";
            }
            if (page is "grades" or "transcript" or "dashboard")
            {
                model.AcademicResults = new StudentGradesPage { StudentId = studentId };
                await _repository.LoadStudentGradesAsync(model.AcademicResults);
            }
            if (page is "enrollments" or "enrollment" or "dashboard")
            {
                var workspace = new StudentEnrollmentsViewModel
                {
                    StudentId = studentId,
                    Semesters = await _repository.GetSemestersAsync()
                };
                model.StudentEnrollments = workspace;
                var selected = workspace.Semesters.FirstOrDefault(s => s.SemesterId.Trim() == semesterId?.Trim())
                    ?? workspace.Semesters.FirstOrDefault(s => s.IsCurrent);
                workspace.SelectedSemesterId = selected?.SemesterId.Trim() ?? "";
                if (selected is null)
                    model.StudentDataError = "No current semester is available.";
                else
                {
                    workspace.Enrollments = await _repository.GetStudentEnrollmentsAsync(studentId, workspace.SelectedSemesterId);
                    if (page is "enrollments" or "enrollment")
                        workspace.Window = (await _repository.GetEnrollmentWindowsAsync(studentId, workspace.SelectedSemesterId)).FirstOrDefault();
                    if (page == "enrollment")
                    {
                        model.Catalog = await _repository.GetStudentCourseOfferingsAsync(studentId, workspace.SelectedSemesterId);
                    }
                }
            }
        }
        catch (SqlException)
        {
            model.StudentDataError = "Your academic data could not be loaded. Please try again later.";
        }

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Enroll(string offeringId, string? semesterId) =>
        ChangeEnrollmentAsync(offeringId, semesterId, false);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Withdraw(string offeringId, string? semesterId) =>
        ChangeEnrollmentAsync(offeringId, semesterId, true);

    private async Task<IActionResult> ChangeEnrollmentAsync(string? offeringId, string? semesterId, bool withdraw)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null || string.IsNullOrWhiteSpace(user.StudentId)) return Forbid();
        offeringId = offeringId?.Trim();
        if (string.IsNullOrEmpty(offeringId) || offeringId.Length > 11)
            TempData["StudentEnrollmentError"] = "Select a valid course offering.";
        else
        {
            try
            {
                if (withdraw) await _repository.WithdrawStudentAsync(user.StudentId.Trim(), offeringId);
                else await _repository.EnrollStudentAsync(user.StudentId.Trim(), offeringId);
                TempData["StudentEnrollmentSuccess"] = withdraw ? "Course withdrawn successfully." : "Course enrolled successfully.";
            }
            catch (SqlException ex)
            {
                TempData["StudentEnrollmentError"] = ex.Number switch
                {
                    50025 => "Student record not found.",
                    50026 => "Course offering not found.",
                    50027 => "This offering is full.",
                    50028 => "You are already enrolled in this course this semester.",
                    50029 => "You have already passed this course.",
                    50030 => "A prerequisite has not been passed.",
                    50031 => "This course would exceed the semester credit limit.",
                    50032 => "This course conflicts with your schedule.",
                    50046 => "Your department does not have access to this course.",
                    50048 => "The enrollment window is closed or has not been set.",
                    50049 => "The withdrawal period is closed or has not been set.",
                    50041 => "Enrollment not found.",
                    _ => "The enrollment could not be updated. Please try again later."
                };
            }
        }
        return RedirectToAction(nameof(Index), new { page = "enrollment", semesterId });
    }
}
