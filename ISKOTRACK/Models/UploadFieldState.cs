namespace ISKOTrack.Models
{
    // One file box on the Apply or Edit page: the requirement, and the file already uploaded for it (Edit only).
    public class UploadFieldState
    {
        public ScholarshipRequirement Requirement { get; set; } = new ScholarshipRequirement();

        public ApplicationDocument? Existing { get; set; }
    }
}
