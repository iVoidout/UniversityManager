using Microsoft.AspNetCore.Mvc;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Instructor")]
public class InstructorPortalController : Controller
{
    public IActionResult Index(string page = "dashboard")
    {
        var model = PortalPages.Create("Instructor", page);
        return model is null ? NotFound() : View(model);
    }
}
