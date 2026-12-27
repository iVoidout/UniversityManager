using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;

namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class OfferingPlanningController : Controller
{
    private readonly UniversityRepository _repository;
    public OfferingPlanningController(UniversityRepository repository) => _repository = repository;

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string offeringId)
    {
        if (string.IsNullOrWhiteSpace(offeringId) || offeringId.Length != 11)
            return BadRequest();
        try
        {
            await _repository.DeleteOfferingAsync(offeringId);
            TempData["OfferingSuccess"] = "Offering and its weekly meetings deleted.";
        }
        catch (SqlException ex)
        {
            TempData["PlanningError"] = ex.Number switch
            {
                50130 => "Offering not found.",
                50131 or 547 => "This offering is in use and cannot be deleted.",
                _ => "The offering could not be deleted."
            };
            return RedirectToAction(nameof(Schedule), new { offeringId });
        }
        return RedirectToAction("Index", "CourseOfferings");
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new OfferingForm();
        await LoadOfferingOptionsAsync(form);
        form.SemesterId = form.Semesters.FirstOrDefault(s => s.IsCurrent)?.SemesterId;
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OfferingForm form)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await _repository.AddOfferingAsync(form);
                TempData["PlanningSuccess"] = "Course offering created. Select it to add a schedule.";
                return RedirectToAction(nameof(Schedule));
            }
            catch (SqlException ex) { ModelState.AddModelError("", PlanningError(ex.Number)); }
        }
        await LoadOfferingOptionsAsync(form);
        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Schedule(string? offeringId)
    {
        var form = new ScheduleForm { OfferingId = offeringId };
        await LoadScheduleOptionsAsync(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Schedule(ScheduleForm form)
    {
        if (form.StartTime >= form.EndTime)
            ModelState.AddModelError(nameof(form.EndTime), "End time must be after start time.");
        if (ModelState.IsValid)
        {
            try
            {
                await _repository.AddScheduleAsync(form);
                TempData["PlanningSuccess"] = "Schedule entry added.";
                return RedirectToAction(nameof(Schedule), new { offeringId = form.OfferingId });
            }
            catch (SqlException ex) { ModelState.AddModelError("", PlanningError(ex.Number)); }
        }
        await LoadScheduleOptionsAsync(form);
        return View(form);
    }

    private async Task LoadOfferingOptionsAsync(OfferingForm form)
    {
        try
        {
            form.Courses = await _repository.GetCourseOptionsAsync();
            form.Instructors = await _repository.GetInstructorOptionsAsync();
            form.Semesters = await _repository.GetSemestersAsync();
        }
        catch (SqlException ex) { ModelState.AddModelError("", PlanningError(ex.Number)); }
    }

    private async Task LoadScheduleOptionsAsync(ScheduleForm form)
    {
        try
        {
            form.Offerings = await _repository.GetAllAsync();
            form.Rooms = await _repository.GetRoomOptionsAsync();
            if (!string.IsNullOrWhiteSpace(form.OfferingId) && form.OfferingId.Length <= 11)
                form.Entries = await _repository.GetScheduleEntriesAsync(form.OfferingId);
        }
        catch (SqlException ex) { ModelState.AddModelError("", PlanningError(ex.Number)); }
    }

    private static string PlanningError(int number) => number switch
    {
        50006 => "No current semester is set.",
        50009 => "The group limit has been reached.",
        50005 => "The semester does not exist.",
        50011 => "The course does not exist.",
        50012 => "The instructor does not exist.",
        50013 or 50014 => "The exam date must fall within the semester.",
        50017 => "The offering does not exist.",
        50018 => "The classroom is unavailable.",
        50019 or 50020 => "Choose a valid day and time range.",
        50021 => "This offering already has a schedule at that time.",
        50022 => "The classroom is occupied at that time.",
        50023 => "The instructor is teaching at that time.",
        _ => $"The database operation failed (SQL error {number})."
    };
}
