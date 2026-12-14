namespace ISKOTrack.Models
{
    public class ApplyButtonState
    {
        public int ScholarshipId { get; set; }

        public bool Closed { get; set; }

        public bool NotOpenYet { get; set; }

        public DateTime? OpensOn { get; set; }

        public bool Unavailable { get; set; }

        public bool NotEligible { get; set; }

        public int? ApplicationId { get; set; }
    }
}
