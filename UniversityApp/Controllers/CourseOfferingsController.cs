using Microsoft.AspNetCore.Mvc;
using UniversityApp.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class CourseOfferingsController : Controller
{
    private readonly UniversityRepository _repository;

    public CourseOfferingsController(UniversityRepository repository)
    {
        _repository = repository;
    }

    
    
   public async Task<IActionResult> Index(string? semesterId)
    {
        ViewBag.Semesters = new List<Semester>();
        ViewBag.SelectedSemester = semesterId;

        try
        {
            ViewBag.Semesters = await _repository.GetSemestersAsync();
            var offerings = await _repository.GetAllAsync(semesterId);
            return View(offerings);
        }
        catch (SqlException ex)
        {
            ViewBag.ErrorMessage = ex.Number == 50039
                ? "The selected semester does not exist."
                : "Course offerings could not be loaded. Check the database connection.";
            return View(new List<CourseOffering>());
        }
    }

}
