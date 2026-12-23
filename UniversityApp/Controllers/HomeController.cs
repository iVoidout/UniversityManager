using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using UniversityApp.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace UniversityApp.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IConfiguration _configuration;

    public HomeController(
        ILogger<HomeController> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Section(string id)
    {
        var section = UniversitySections.All.FirstOrDefault(s => s.Slug == id);
        return section is null ? NotFound() : View(section);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    public async Task<IActionResult> DatabaseTest()
    {
         var connectionString = _configuration.GetConnectionString("UniversityDB");

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand(
                "pr_CourseOfferings_Show", connection);

            command.CommandType = System.Data.CommandType.StoredProcedure;

            await using var reader = await command.ExecuteReaderAsync();

            int count = 0;

            while (await reader.ReadAsync())
            {
                count++;
            }

            return Content($"Stored procedure executed successfully! Rows returned: {count}");
        }
        catch (Exception ex)
        {
            return Content($"Error: {ex.Message}");
        }
    }
    
}
