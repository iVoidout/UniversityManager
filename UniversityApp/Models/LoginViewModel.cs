using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public class LoginViewModel
{
    [Required]
    [Display(Name = "Username or Email")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}