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

        if (string.IsNullOrEmpty(connectionString))
            return Content("Connection string 'UniversityDB' was not found.");

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();

            await using var command = new SqlCommand("SELECT DB_NAME()", connection);
            var databaseName = await command.ExecuteScalarAsync();

            return Content($"Connected successfully! Database: {databaseName}");
        }
        catch (Exception ex)
        {
            return Content($"Connection failed: {ex.Message}");
        }
    }
    
}
