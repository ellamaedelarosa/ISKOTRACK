using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

public class ApplicationDocument
{
    [Key]
    public int ApplicationDocumentId { get; set; }

    [Required]
    public int ApplicationId { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public ScholarshipApplication? Application { get; set; }

    [Required]
    public int RequirementId { get; set; }

    [ForeignKey(nameof(RequirementId))]
    public ScholarshipRequirement? Requirement { get; set; }

    [Required]
    [StringLength(255)]
    public string OriginalFileName { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string StoredFilePath { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long FileSizeBytes { get; set; }

    [Required]
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;

    [Required]
    [StringLength(20)]
    public string Status { get; set; } =
        ApplicationDocumentStatuses.Pending;

    [StringLength(1000)]
    public string? AdminRemarks { get; set; }

    [NotMapped]
    public bool IsImage =>
        ContentType.StartsWith("image/", StringComparison.Ordinal);
}
