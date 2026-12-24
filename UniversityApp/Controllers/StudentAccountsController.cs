using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UniversityApp.Data;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class StudentAccountsController : Controller
{
    private readonly UniversityRepository _repository;
    private readonly UserManager<ApplicationUser> _userManager;

    public StudentAccountsController(
        UniversityRepository repository,
        UserManager<ApplicationUser> userManager)
    {
        _repository = repository;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, int page = 1)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (search?.Length > 10)
            return BadRequest("Student IDs and national IDs contain at most 10 characters.");
        var result = await _repository.GetStudentAccountsAsync(search, page);
        var students = result.Students;
        ViewData["Search"] = search;
        ViewData["Page"] = result.Page;
        ViewData["Total"] = result.Total;

        foreach (var student in students)
        {
            var user = await _userManager.FindByNameAsync(student.StudentId);

            student.HasAccount = user != null;

            if (user != null)
            {
                student.HasStudentRole =
                    await _userManager.IsInRoleAsync(user, "Student");

                student.IsLockedOut =
                    await _userManager.IsLockedOutAsync(user);
            }
        }

        return View(students);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAccount(string studentId)
    {
        var nationalId = await _repository.GetStudentNationalIdAsync(studentId);

        if (nationalId == null)
        {
            TempData["Error"] = "Student not found.";
            return RedirectToAction(nameof(Index));
        }

        var existingUser = await _userManager.FindByNameAsync(studentId);

        if (existingUser != null)
        {
            TempData["Error"] = "An account already exists for this student.";
            return RedirectToAction(nameof(Index));
        }

        var user = new ApplicationUser
        {
            UserName = studentId,
            StudentId = studentId
        };

        var result = await _userManager.CreateAsync(user, nationalId);

        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(
                "; ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Student");

        if (!roleResult.Succeeded)
        {
            TempData["Error"] =
                "Account created, but role assignment failed: " +
                string.Join("; ", roleResult.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = $"Account created for {studentId}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RepairRole(string studentId)
    {
        var user = await _userManager.FindByNameAsync(studentId);

        if (user == null || user.StudentId != studentId)
        {
            TempData["Error"] = "Student account not found or incorrectly linked.";
            return RedirectToAction(nameof(Index));
        }

        if (!await _userManager.IsInRoleAsync(user, "Student"))
        {
            var result = await _userManager.AddToRoleAsync(user, "Student");

            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(
                    "; ", result.Errors.Select(e => e.Description));

                return RedirectToAction(nameof(Index));
            }
        }

        TempData["Success"] = $"Student role verified for {studentId}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string studentId)
    {
        var user = await _userManager.FindByNameAsync(studentId);

        if (user == null || user.StudentId != studentId)
        {
            TempData["Error"] = "Student account not found or incorrectly linked.";
            return RedirectToAction(nameof(Index));
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, 
            (await _repository.GetStudentNationalIdAsync(studentId))!);

        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join(
                "; ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = $"Password reset for {studentId}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAccountStatus(string studentId, bool disable)
    {
        var user = await _userManager.FindByNameAsync(studentId);

        if (user == null || user.StudentId != studentId)
        {
            TempData["Error"] = "Student account not found or incorrectly linked.";
            return RedirectToAction(nameof(Index));
        }

        user.LockoutEnabled = true;

        var result = await _userManager.SetLockoutEndDateAsync(
            user,
            disable ? DateTimeOffset.MaxValue : null);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? (disable ? "Account disabled." : "Account enabled.")
                : "Could not update account status.";

        return RedirectToAction(nameof(Index));
    }
}
