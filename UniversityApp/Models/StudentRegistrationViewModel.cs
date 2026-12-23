using System.ComponentModel.DataAnnotations;

namespace UniversityApp.Models;

public class StudentRegistrationViewModel
{
    [Required, StringLength(100)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = "";

    [Required, StringLength(100)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = "";

    [Required, StringLength(10, MinimumLength = 10)]
    [Display(Name = "National ID")]
    public string NationalId { get; set; } = "";

    [Range(1, 2)]
    public byte? Gender { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Birth date")]
    public DateTime? BirthDate { get; set; }

    [StringLength(15)]
    [Phone]
    public string? Phone { get; set; }

    [Required]
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Required, StringLength(4, MinimumLength = 4)]
    [Display(Name = "Entry semester")]
    public string? EntrySemesterId { get; set; }

    [Required]
    [Display(Name = "Student status")]
    public int? StatusId { get; set; }

    public List<Semester> Semesters { get; set; } = new();
    public List<RegistrationOption> Departments { get; set; } = new();
    public List<RegistrationOption> Statuses { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

public class RegistrationOption
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
