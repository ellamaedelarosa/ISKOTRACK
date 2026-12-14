namespace ISKOTrack.Models
{
    // What the "Eligibility rules" and "Requirements" cards of a scholarship need.
    public class ScholarshipRulesState
    {
        public int ScholarshipId { get; set; }

        public List<EligibilityCriterion> Criteria { get; set; } = new();

        public List<ScholarshipRequirement> Requirements { get; set; } = new();

        // true on the admin's Edit page: show Add / Edit / Delete
        public bool Manage { get; set; }

        // true when the signed-in person is a student
        public bool IsStudent { get; set; }

        // the student's profile is saved, so a match can be shown
        public bool HasProfile { get; set; }

        // the student's match with this scholarship (null unless IsStudent and HasProfile)
        public ScholarshipMatch? Match { get; set; }
    }
}
