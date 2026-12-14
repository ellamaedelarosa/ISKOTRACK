namespace ISKOTrack.Models;

public class ApplicationDocumentsViewModel
{
    public ScholarshipApplication Application { get; set; } = null!;

    public IReadOnlyList<ScholarshipRequirement>
        Requirements
    { get; set; } =
        new List<ScholarshipRequirement>();

    public IReadOnlyList<ApplicationDocument>
        Documents
    { get; set; } =
        new List<ApplicationDocument>();
}