using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

public class Notification
{
    [Key]
    public int NotificationId { get; set; }

    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public ApplicationUser? User { get; set; }

    [Required]
    [StringLength(30)]
    public string Kind { get; set; } = NotificationKinds.Application;

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Message { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Url { get; set; }

    [StringLength(120)]
    public string? DedupeKey { get; set; }

    public bool IsRead { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public static class NotificationKinds
{
    public const string Application = "Application";
    public const string Document = "Document";
    public const string Announcement = "Announcement";
    public const string Deadline = "Deadline";

    public static string Label(string kind)
    {
        return kind switch
        {
            Document => "Document",
            Announcement => "Announcement",
            Deadline => "Deadline",
            _ => "Application"
        };
    }

    public static string Chip(string kind)
    {
        return kind switch
        {
            Document => "chip-info",
            Announcement => "chip-neutral",
            Deadline => "chip-warn",
            _ => "chip-good"
        };
    }
}
