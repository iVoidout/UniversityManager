using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace UniversityApp.Controllers;

[AllowAnonymous]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (!User.Identity?.IsAuthenticated ?? true)
            return RedirectToAction("Login", "Account");

        if (User.IsInRole("Admin"))
            return RedirectToAction("Index", "AdminPortal");

        if (User.IsInRole("Student"))
            return RedirectToAction("Index", "StudentPortal");

        if (User.IsInRole("Instructor"))
            return RedirectToAction("Index", "InstructorPortal");

        return RedirectToAction("AccessDenied", "Account");
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult Error()
    {
        return View();
    }
}