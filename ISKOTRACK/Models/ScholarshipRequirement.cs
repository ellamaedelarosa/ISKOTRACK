using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

public class ScholarshipRequirement
{
    [Key]
    public int RequirementId { get; set; }

    [Required]
    public int ScholarshipId { get; set; }

    [ForeignKey(nameof(ScholarshipId))]
    public Scholarship? Scholarship { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    public bool IsRequired { get; set; } = true;

    // Only .pdf, .jpg and .png, e.g. "pdf,jpg,png".
    [StringLength(200)]
    [RegularExpression(
        @"^\s*\.?(pdf|jpe?g|png)(\s*[,;]\s*\.?(pdf|jpe?g|png))*\s*$",
        ErrorMessage = "Allowed file types can only be pdf, jpg or png.")]
    public string? AllowedFileTypes { get; set; }

    // 5 MB at most.
    [Range(1, 5 * 1024 * 1024,
        ErrorMessage = "The maximum file size must be between 1 byte and 5 MB.")]
    public int? MaxFileSizeBytes { get; set; }
}