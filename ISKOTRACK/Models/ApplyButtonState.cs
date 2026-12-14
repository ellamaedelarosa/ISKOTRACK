namespace ISKOTrack.Models
{
    // What the Apply button needs to know: did this student already apply, is the scholarship open,
    // and does the student meet its strict rules.
    public class ApplyButtonState
    {
        public int ScholarshipId { get; set; }

        // The deadline has passed.
        public bool Closed { get; set; }

        // Applications have not opened yet; OpensOn says when.
        public bool NotOpenYet { get; set; }

        public DateTime? OpensOn { get; set; }

        // Draft or Inactive: not accepting applications.
        public bool Unavailable { get; set; }

        // The student misses a strict eligibility rule.
        public bool NotEligible { get; set; }

        // Set when the signed-in student already applied (and did not cancel).
        public int? ApplicationId { get; set; }
    }
}
