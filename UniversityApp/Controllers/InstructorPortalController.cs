using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

[Authorize(Roles = "Instructor")]
public class InstructorPortalController : Controller
{
    private readonly UniversityRepository _repository;
    private readonly UserManager<ApplicationUser> _userManager;

    public InstructorPortalController(
        UniversityRepository repository,
        UserManager<ApplicationUser> userManager)
    {
        _repository = repository;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string page = "dashboard",
        string? offeringId = null)
    {
        var model = PortalPages.Create("Instructor", page);

        if (model is null)
            return NotFound();

        // Identify the currently logged-in instructor.
        var user = await _userManager.GetUserAsync(User);

        if (user?.StaffId is not int staffId)
            return Forbid();
        
        if (page is "information" or "dashboard")
        {
            model.Information =
                await _repository.GetStaffInformationAsync(staffId);
        }
        try
        {
            // Load only this instructor's teaching assignments.
            var teaching = new InstructorWorkspace
            {
                InstructorId = staffId,

                Offerings = await _repository.GetInstructorOfferingsAsync(
                    staffId, null),

                TeachingSchedule = await _repository.GetTeachingScheduleAsync(
                    staffId, null)
            };

            // Load a roster only when the requested offering
            // actually belongs to this instructor.
            if (!string.IsNullOrWhiteSpace(offeringId) &&
                teaching.Offerings.Any(o => o.Id == offeringId))
            {
                teaching.OfferingId = offeringId;

                teaching.Roster =
                    await _repository.GetOfferingRosterAsync(offeringId);

                teaching.Meetings =
                    await _repository.GetScheduleEntriesAsync(offeringId);
            }

            model.Teaching = teaching;
        }
        catch (SqlException ex)
        {
            model.Teaching = new InstructorWorkspace
            {
                InstructorId = staffId,
                ErrorMessage =
                    $"Teaching information could not be loaded (SQL error {ex.Number})."
            };
        }

        return View(model);
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGrade(GradeForm form)
    {
        // Never trust an instructor ID submitted by the form.
        // Get it from the authenticated Identity account.
        var user = await _userManager.GetUserAsync(User);

        if (user?.StaffId is not int instructorId)
            return Forbid();
        
        if (form.Grade is decimal grade &&
            decimal.Round(grade, 2) != grade)
        {
            TempData["GradeError"] =
                "Grades can have at most two decimal places.";

            return RedirectToAction(
                nameof(Index),
                new { page = "grades", offeringId = form.OfferingId });
        }

        if (!ModelState.IsValid)
        {
            TempData["GradeError"] =
                "Enter a valid grade between 0 and 20.";

            return RedirectToAction(
                nameof(Index),
                new { page = "grades", offeringId = form.OfferingId });
        }

        try
        {
            var saved = await _repository.SaveInstructorGradeAsync(
                instructorId,
                form);

            if (!saved)
            {
                TempData["GradeError"] =
                    "You cannot update this grade. The course offering or enrollment does not belong to you.";
            }
            else
            {
                TempData["GradeSuccess"] = "Grade saved successfully.";
            }
        }
        catch (SqlException ex)
        {
            TempData["GradeError"] =
                $"The grade could not be saved (SQL error {ex.Number}).";
        }

        
        return RedirectToAction(
            nameof(Index),
            new { page = "grades", offeringId = form.OfferingId });
    }

}