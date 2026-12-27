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

    public async Task<IActionResult> Index(string page = "dashboard")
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
                var selected = workspace.Semesters.FirstOrDefault(s => s.IsCurrent);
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
                        model.Planner = await LoadPlannerAsync(studentId, workspace.SelectedSemesterId);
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

    private async Task<EnrollmentPlanner> LoadPlannerAsync(string studentId, string? semesterId)
    {
        var planner = new EnrollmentPlanner { SemesterId = semesterId };
        if (string.IsNullOrEmpty(semesterId)) return planner;
        planner.Window = (await _repository.GetEnrollmentWindowsAsync(studentId, semesterId)).FirstOrDefault();
        if (planner.IsOpen)
            planner.Offerings = await _repository.GetPlannerOfferingsAsync(studentId, semesterId);
        return planner;
    }

    [HttpGet]
    public async Task<IActionResult> PlannerAvailability()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null || string.IsNullOrWhiteSpace(user.StudentId)) return Forbid();
        try
        {
            var current = (await _repository.GetSemestersAsync()).FirstOrDefault(s => s.IsCurrent);
            return Json(await LoadPlannerAsync(user.StudentId.Trim(), current?.SemesterId.Trim()));
        }
        catch (SqlException)
        {
            return StatusCode(503, new { message = "Availability could not be refreshed." });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(string[] offeringIds)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null || string.IsNullOrWhiteSpace(user.StudentId)) return Forbid();
        try
        {
            var current = (await _repository.GetSemestersAsync()).FirstOrDefault(s => s.IsCurrent);
            var planner = await LoadPlannerAsync(user.StudentId.Trim(), current?.SemesterId.Trim());
            var results = new List<PlannerEnrollmentResult>();
            var ids = (offeringIds ?? []).Distinct().ToList();
            var requested = planner.Offerings.Where(o => ids.Contains(o.OfferingId)).ToList();
            var conflicting = new HashSet<string>();
            static bool Overlaps(PlannerOffering x, PlannerOffering y) =>
                x.Meetings.Any(a => y.Meetings.Any(b =>
                    a.Day == b.Day && a.Start < b.End && b.Start < a.End));
            foreach (var offering in requested)
            {
                if (planner.Offerings.Any(existing => existing.Enrolled &&
                    existing.OfferingId != offering.OfferingId && Overlaps(offering, existing)))
                    conflicting.Add(offering.OfferingId);
            }
            for (var i = 0; i < requested.Count; i++)
            for (var j = i + 1; j < requested.Count; j++)
            {
                if (Overlaps(requested[i], requested[j]))
                {
                    conflicting.Add(requested[i].OfferingId);
                    conflicting.Add(requested[j].OfferingId);
                }
            }
            foreach (var id in ids)
            {
                if (conflicting.Contains(id))
                {
                    results.Add(new(id, false, "This offering overlaps another selected offering. Change or remove one before enrolling."));
                    continue;
                }
                var offering = planner.Offerings.FirstOrDefault(o => o.OfferingId == id);
                if (offering is null || offering.Enrolled)
                {
                    results.Add(new(id, false, "Offering is unavailable or already enrolled."));
                    continue;
                }
                try
                {
                    await _repository.EnrollStudentAsync(user.StudentId.Trim(), id);
                    results.Add(new(id, true, "Enrolled."));
                }
                catch (SqlException ex)
                {
                    results.Add(new(id, false, EnrollmentMessage(ex.Number)));
                }
            }
            return Json(new { results });
        }
        catch (SqlException)
        {
            return StatusCode(503, new { message = "Enrollment could not be completed. Refresh before trying again." });
        }
    }

    private static string EnrollmentMessage(int number) => number switch
    {
        50025 => "Student record not found.",
        50026 => "Course offering not found.",
        50027 => "This offering is full.",
        50028 => "You are already enrolled in this course this semester.",
        50029 => "You have already passed this course.",
        50030 => "A prerequisite has not been passed.",
        50031 => "This course would exceed the credit limit.",
        50032 => "This course conflicts with your schedule.",
        50046 => "Your department does not have access to this course.",
        50048 => "The enrollment window is closed or has not been set.",
        _ => "The offering could not be enrolled. Please try again."
    };

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> PlannerWithdraw(string offeringId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null || string.IsNullOrWhiteSpace(user.StudentId)) return Forbid();
        try
        {
            var current = (await _repository.GetSemestersAsync()).FirstOrDefault(s => s.IsCurrent);
            var planner = await LoadPlannerAsync(user.StudentId.Trim(), current?.SemesterId.Trim());
            if (!planner.IsOpen || !planner.Offerings.Any(o => o.OfferingId == offeringId && o.Enrolled))
                return BadRequest(new { message = "This enrollment cannot be withdrawn now." });
            await _repository.WithdrawStudentAsync(user.StudentId.Trim(), offeringId);
            return Json(new { message = "Course withdrawn." });
        }
        catch (SqlException ex)
        {
            return BadRequest(new { message = ex.Number == 50049
                ? "The enrollment window has closed." : "Withdrawal could not be completed." });
        }
    }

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
