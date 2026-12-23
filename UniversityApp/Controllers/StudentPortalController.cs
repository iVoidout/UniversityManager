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

        if (page == "information")
        {
            var user = await _userManager.GetUserAsync(User);

            if (user is null || string.IsNullOrWhiteSpace(user.StudentId))
                return Forbid();

            try
            {
                model.Information =
                    await _repository.GetStudentInformationAsync(user.StudentId);
            }
            catch (SqlException)
            {
                ViewData["InformationError"] =
                    "Your information could not be loaded. Please try again later.";
            }
        }

        if (page == "enrollment")
        {
            try
            {
                model.Catalog = await _repository.GetAllAsync();
            }
            catch (SqlException)
            {
                ViewData["CatalogError"] =
                    "Course offerings could not be loaded.";
            }
        }

        return View(model);
    }
}