using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ISKOTrack.Models;

public class Announcement
{
    [Key]
    public int AnnouncementId { get; set; }

    [Required]
    [StringLength(450)]
    [BindNever]
    [ValidateNever]
    public string PostedByUserId { get; set; } = string.Empty;

    [ForeignKey(nameof(PostedByUserId))]
    [ValidateNever]
    public ApplicationUser? PostedByUser { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Body { get; set; } = string.Empty;

    [BindNever]
    [ValidateNever]
    public DateTime PostedAtUtc { get; set; } = DateTime.UtcNow;
}