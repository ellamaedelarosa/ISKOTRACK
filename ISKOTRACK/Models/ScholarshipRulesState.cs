namespace ISKOTrack.Models
{
    public class ScholarshipRulesState
    {
        public int ScholarshipId { get; set; }

        public List<EligibilityCriterion> Criteria { get; set; } = new();

        public List<ScholarshipRequirement> Requirements { get; set; } = new();

        public bool Manage { get; set; }

        public bool IsStudent { get; set; }

        public bool HasProfile { get; set; }

        public ScholarshipMatch? Match { get; set; }
    }
}
