using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

public class ScholarshipApplication
{
    [Key]
    public int ApplicationId { get; set; }

    [Required]
    public int StudentProfileId { get; set; }

    [ForeignKey(nameof(StudentProfileId))]
    public StudentProfile? StudentProfile { get; set; }

    [Required]
    public int ScholarshipId { get; set; }

    [ForeignKey(nameof(ScholarshipId))]
    public Scholarship? Scholarship { get; set; }

    [Required]
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;

    [Required]
    [StringLength(30)]
    public string Status { get; set; } =
        ApplicationStatuses.Submitted;

    [StringLength(1000)]
    public string? AdminRemarks { get; set; }

    public ICollection<ApplicationStatusHistory> StatusHistory { get; set; } =
        new List<ApplicationStatusHistory>();

    public ICollection<ApplicationDocument> Documents { get; set; } =
        new List<ApplicationDocument>();

    // The reference number shown to students and admins, e.g. APP-00012.
    [NotMapped]
    public string ReferenceNo => "APP-" + ApplicationId.ToString("D5");

    // Students may edit or cancel only while the application is still Pending (stored as "Submitted").
    [NotMapped]
    public bool IsPending => Status == ApplicationStatuses.Submitted;
}