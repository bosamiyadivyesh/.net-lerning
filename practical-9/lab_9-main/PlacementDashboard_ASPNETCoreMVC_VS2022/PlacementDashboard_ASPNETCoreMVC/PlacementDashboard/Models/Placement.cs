using System.ComponentModel.DataAnnotations;

namespace PlacementDashboard.Models;

public class Placement
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Student Name")]
    public string StudentName { get; set; } = "";

    [Required, StringLength(20)]
    [Display(Name = "Enrollment Number")]
    public string EnrollmentNo { get; set; } = "";

    [Required, StringLength(80)]
    public string Department { get; set; } = "";

    [Required, StringLength(100)]
    [EmailAddress]
    public string Email { get; set; } = "";

    [StringLength(100)]
    [Display(Name = "Company Name")]
    public string? CompanyName { get; set; }

    [Range(0, 100)]
    [Display(Name = "Package (LPA)")]
    public decimal PackageLpa { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Not Placed";

    [DataType(DataType.Date)]
    [Display(Name = "Placement Date")]
    public DateTime? PlacementDate { get; set; }
}
