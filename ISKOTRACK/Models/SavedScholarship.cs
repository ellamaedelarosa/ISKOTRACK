using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

public class SavedScholarship
{
    [Key]
    public int SavedScholarshipId { get; set; }

    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser? User { get; set; }

    [Required]
    public int ScholarshipId { get; set; }

    [ForeignKey(nameof(ScholarshipId))]
    public Scholarship? Scholarship { get; set; }

    [Required]
    public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
}