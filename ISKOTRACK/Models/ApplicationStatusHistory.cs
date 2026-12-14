using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

public class ApplicationStatusHistory
{
    [Key]
    public int HistoryId { get; set; }

    [Required]
    public int ApplicationId { get; set; }

    [ForeignKey(nameof(ApplicationId))]
    public ScholarshipApplication? Application { get; set; }

    [Required]
    [StringLength(450)]
    public string ChangedByUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(ChangedByUserId))]
    public ApplicationUser? ChangedByUser { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } =
        ApplicationStatuses.Submitted;

    [Required]
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;

    [StringLength(1000)]
    public string? Remarks { get; set; }
}