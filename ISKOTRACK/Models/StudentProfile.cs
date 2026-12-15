using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ISKOTrack.Models;

public class StudentProfile
{
    [Key]
    public int StudentProfileId { get; set; }

    [Required]
    [BindNever]
    [ValidateNever]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    [BindNever]
    [ValidateNever]
    public ApplicationUser? User { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "PUP Student Number")]
    [RegularExpression(
        @"^\d{4}-\d{5}-[A-Za-z]{2}-\d$",
        ErrorMessage = "Use format 2025-04611-MN-0.")]
    public string StudentNumber { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "Member ID")]
    public string? MemberId { get; set; }

    [Required]
    [StringLength(100)]
    public string Campus { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string College { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Program { get; set; } = string.Empty;

    [Required]
    [Range(1, 5)]
    [Display(Name = "Year Level")]
    public int YearLevel { get; set; }

    [Required]
    [Range(typeof(decimal), "1.00", "5.00")]
    public decimal Gwa { get; set; }

    [Required]
    [StringLength(100)]
    [Display(Name = "Income Bracket")]
    public string IncomeBracket { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    [Display(Name = "Enrollment Status")]
    public string EnrollmentStatus { get; set; } = "Not Enrolled";

    [StringLength(20)]
    [Display(Name = "School Year")]
    public string? EnrolledSchoolYear { get; set; }

    [StringLength(20)]
    [Display(Name = "Semester")]
    public string? EnrolledSemester { get; set; }

}
