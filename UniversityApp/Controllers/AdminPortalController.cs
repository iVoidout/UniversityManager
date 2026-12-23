using Microsoft.AspNetCore.Mvc;
using UniversityApp.Models;
using Microsoft.AspNetCore.Authorization;
namespace UniversityApp.Controllers;

[Authorize(Roles = "Admin")]
public class AdminPortalController : Controller
{
    public IActionResult Index() => View(PortalPages.Create("Admin", "dashboard"));
}
