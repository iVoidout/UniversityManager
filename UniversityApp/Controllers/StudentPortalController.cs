using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using UniversityApp.Data;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Student")]
public class StudentPortalController : Controller
{
    private readonly UniversityRepository _repository;
    public StudentPortalController(UniversityRepository repository) => _repository = repository;

    public async Task<IActionResult> Index(string page = "dashboard")
    {
        var model = PortalPages.Create("Student", page);
        if (model is null) return NotFound();
        if (page == "enrollment")
        {
            try { model.Catalog = await _repository.GetAllAsync(); }
            catch (SqlException) { ViewData["CatalogError"] = "Course offerings could not be loaded."; }
        }
        return View(model);
    }
}
