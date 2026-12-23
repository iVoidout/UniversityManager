using Microsoft.AspNetCore.Mvc;
using UniversityApp.Models;

namespace UniversityApp.Controllers;

public class AdminPortalController : Controller
{
    public IActionResult Index() => View(PortalPages.Create("Admin", "dashboard"));
}
