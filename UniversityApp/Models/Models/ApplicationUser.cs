using Microsoft.AspNetCore.Identity;

namespace UniversityApp.Models;

public class ApplicationUser : IdentityUser
{
    public string? StudentId { get; set; }

    public int? StaffId { get; set; }
}