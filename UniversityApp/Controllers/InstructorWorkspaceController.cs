using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class InstructorWorkspaceController : Controller
{
    private readonly UniversityRepository _repository;
    public InstructorWorkspaceController(UniversityRepository repository) => _repository = repository;

    [HttpGet]
    public async Task<IActionResult> Index(int? instructorId, string? semesterId, string? offeringId)
    {
        var page = new InstructorWorkspace
        {
            InstructorId = instructorId,
            SemesterId = string.IsNullOrWhiteSpace(semesterId) ? null : semesterId,
            OfferingId = offeringId
        };
        try
        {
            page.Instructors = await _repository.GetInstructorOptionsAsync();
            page.Semesters = await _repository.GetSemestersAsync();
            if (instructorId is int id && page.Instructors.Any(i => i.Id == id))
            {
                page.Offerings = await _repository.GetInstructorOfferingsAsync(id, page.SemesterId);
                page.TeachingSchedule = await _repository.GetTeachingScheduleAsync(id, page.SemesterId);
                if (offeringId is not null && page.Offerings.Any(o => o.Id == offeringId))
                {
                    page.Roster = await _repository.GetOfferingRosterAsync(offeringId);
                    page.Meetings = await _repository.GetScheduleEntriesAsync(offeringId);
                }
                else page.OfferingId = null;
            }
            else page.OfferingId = null;
        }
        catch (SqlException ex) { page.ErrorMessage = $"Instructor data could not be loaded (SQL error {ex.Number})."; }
        return View(page);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGrade(GradeForm form)
    {
        if (form.Grade is decimal grade && decimal.Round(grade, 2) != grade)
            ModelState.AddModelError(nameof(form.Grade), "Use at most two decimal places.");
        if (!ModelState.IsValid)
            TempData["GradeError"] = "Enter a grade between 0 and 20 with at most two decimal places.";
        else
        {
            try
            {
                if (await _repository.SaveGradeAsync(form))
                    TempData["GradeSuccess"] = "Grade saved.";
                else TempData["GradeError"] = "The enrollment no longer belongs to this offering.";
            }
            catch (SqlException ex) { TempData["GradeError"] = $"Grade could not be saved (SQL error {ex.Number})."; }
        }
        return RedirectToAction(nameof(Index), new { form.InstructorId, form.SemesterId, form.OfferingId });
    }
}
