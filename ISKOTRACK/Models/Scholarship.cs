using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

public class Scholarship : IValidatableObject
{
    public int ScholarshipId { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Provider { get; set; } = string.Empty;

   
    public string? Description { get; set; }

    [Display(Name = "Award amount")]
    [Range(typeof(decimal), "0.01", "999999999.99",
        ErrorMessage = "Award amount must be greater than 0.")]
    public decimal? AwardAmount { get; set; }

    // The first day students can apply. Empty means open right away.
    [Display(Name = "Opens on")]
    [DataType(DataType.Date)]
    public DateTime? OpensAtUtc { get; set; }

    [DataType(DataType.Date)]
    public DateTime Deadline { get; set; }

    // Draft, Active or Inactive. Students only see Active scholarships.
    [Required]
    [StringLength(20)]
    [Display(Name = "Publication status")]
    public string PublicationStatus { get; set; } =
        PublicationStatuses.Active;

    public ICollection<ScholarshipRequirement> Requirements { get; set; }
        = new List<ScholarshipRequirement>();

    public ICollection<EligibilityCriterion> EligibilityCriteria { get; set; }
        = new List<EligibilityCriterion>();

    [NotMapped]
    public bool IsPublished =>
        PublicationStatus == PublicationStatuses.Active;

    public bool HasOpened(DateTime today)
    {
        return OpensAtUtc == null
            || OpensAtUtc.Value.Date <= today.Date;
    }

    public bool IsClosed(DateTime today)
    {
        return Deadline.Date < today.Date;
    }

    public bool IsAcceptingApplications(DateTime today)
    {
        return IsPublished
            && HasOpened(today)
            && !IsClosed(today);
    }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Description))
        {
            yield return new ValidationResult(
                "Enter a description of the scholarship.",
                new[] { nameof(Description) });
        }

        if (!PublicationStatuses.IsValid(PublicationStatus))
        {
            yield return new ValidationResult(
                "Choose Draft, Active or Inactive.",
                new[] { nameof(PublicationStatus) });
        }

        if (Deadline == default)
        {
            yield return new ValidationResult(
                "Choose the deadline date.",
                new[] { nameof(Deadline) });
        }
        else if (OpensAtUtc != null
            && Deadline.Date <= OpensAtUtc.Value.Date)
        {
            yield return new ValidationResult(
                "The deadline must be after the opening date.",
                new[] { nameof(Deadline) });
        }
    }
}
