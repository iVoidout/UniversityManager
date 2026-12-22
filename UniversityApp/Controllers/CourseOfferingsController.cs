using Microsoft.AspNetCore.Mvc;
using UniversityApp.Data;
using Microsoft.Data.SqlClient;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

public class CourseOfferingsController : Controller
{
    private readonly CourseOfferingRepository _repository;

    public CourseOfferingsController(CourseOfferingRepository repository)
    {
        _repository = repository;
    }

    
    
    public async Task<IActionResult> Index(string? semesterId)
    {
        try
        {
            var offerings = await _repository.GetAllAsync(semesterId);

            ViewBag.SelectedSemester = semesterId;

            return View(offerings);
        }
        catch (SqlException ex)
        {
            ViewBag.SelectedSemester = semesterId;
            ViewBag.ErrorMessage = ex.Message;

            return View(new List<CourseOffering>());
        }
    }


}
