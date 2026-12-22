using Microsoft.AspNetCore.Mvc;
using UniversityApp.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

public class CourseOfferingsController : Controller
{
    private readonly UniversityRepository _repository;

    public CourseOfferingsController(UniversityRepository repository)
    {
        _repository = repository;
    }

    
    
   public async Task<IActionResult> Index(string? semesterId)
    {
        ViewBag.Semesters = await _repository.GetSemestersAsync();
        ViewBag.SelectedSemester = semesterId;

        try
        {
            var offerings = await _repository.GetAllAsync(semesterId);
            return View(offerings);
        }
        catch (SqlException ex)
        {
            ViewBag.ErrorMessage = ex.Message;
            return View(new List<CourseOffering>());
        }
    }

}
