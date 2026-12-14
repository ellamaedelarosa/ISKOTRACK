using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

// A file a student uploaded for one requirement of an application.
// The file itself is kept outside wwwroot (App_Data/uploads) and is only served through
// ApplicationsController.Document, which checks who is asking.
public class ApplicationDocument
{
    [Key]
    public int DocumentId { get; set; }

    [Required]
    public int ApplicationId { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public ScholarshipApplication? Application { get; set; }

    // Empty when the requirement was deleted later; RequirementName still says what it was for.
    public int? RequirementId { get; set; }

    [ForeignKey(nameof(RequirementId))]
    public ScholarshipRequirement? Requirement { get; set; }

    [Required]
    [StringLength(200)]
    public string RequirementName { get; set; } = string.Empty;

    // The name the student's file had.
    [Required]
    [StringLength(255)]
    public string FileName { get; set; } = string.Empty;

    // The generated name on disk. Never taken from the student.
    [Required]
    [StringLength(100)]
    public string StoredFileName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public bool IsImage => ContentType.StartsWith("image/", StringComparison.Ordinal);
}
