using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISKOTrack.Models;

public class EligibilityCriterion
{
    [Key]
    public int EligibilityCriteriaId { get; set; }

    [Required]
    public int ScholarshipId { get; set; }

    [ForeignKey(nameof(ScholarshipId))]
    public Scholarship? Scholarship { get; set; }

    [Required]
    [StringLength(30)]
    [RegularExpression(
        "^(Gwa|College|YearLevel|IncomeBracket)$",
        ErrorMessage =
            "Field must be Gwa, College, YearLevel, or IncomeBracket.")]
    public string Field { get; set; } = string.Empty;

    [Required]
    [StringLength(2)]
    [RegularExpression(
        "^(<=|>=|=)$",
        ErrorMessage =
            "Operator must be <=, >=, or =.")]
    public string Operator { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string RequiredValue { get; set; } = string.Empty;

    public bool IsStrict { get; set; } = true;
}