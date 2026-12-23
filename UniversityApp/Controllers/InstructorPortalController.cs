using Microsoft.AspNetCore.Mvc;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

public class InstructorPortalController : Controller
{
    public IActionResult Index(string page = "dashboard")
    {
        var model = PortalPages.Create("Instructor", page);
        return model is null ? NotFound() : View(model);
    }
}
