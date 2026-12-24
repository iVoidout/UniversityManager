using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;

namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class StaffController : Controller
{
    private readonly UniversityRepository _repository;
    public StaffController(UniversityRepository repository) => _repository = repository;

    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var form = new StaffRegistrationViewModel();
        await LoadOptionsAsync(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(StaffRegistrationViewModel form)
    {
        if (form.BirthDate?.Date > DateTime.Today ||
            (form.BirthDate.HasValue && form.HiringDate.HasValue && form.BirthDate > form.HiringDate))
            ModelState.AddModelError(nameof(form.BirthDate), "Birth date cannot be after today or the hiring date.");
        if (ModelState.IsValid)
        {
            try
            {
                int id = await _repository.RegisterStaffAsync(form);
                TempData["StaffRegistrationSuccess"] = $"Staff registered successfully. Staff ID: {id}.";
                return RedirectToAction(nameof(Register));
            }
            catch (SqlException ex)
            {
                form.ErrorMessage = ex.Number switch
                {
                    50060 => "First and last names are required.",
                    50061 => "National ID must contain 10 characters.",
                    50062 => "Select a valid gender.",
                    50063 => "Hiring date is required.",
                    50064 => "Birth date cannot be after today or the hiring date.",
                    50065 or 2627 or 2601 => "This national ID is already registered.",
                    50004 => "The department does not exist.",
                    50066 => "Select an existing staff role.",
                    50067 => "This department already has a head. Select another department.",
                    _ => "Staff registration could not be completed."
                };
            }
        }
        await LoadOptionsAsync(form);
        return View(form);
    }

    private async Task LoadOptionsAsync(StaffRegistrationViewModel form)
    {
        try
        {
            form.Departments = await _repository.GetDepartmentsAsync();
            form.Roles = await _repository.GetStaffRolesAsync();
        }
        catch (SqlException)
        {
            form.ErrorMessage ??= "Departments and staff roles could not be loaded.";
        }
    }
}
