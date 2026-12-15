namespace ISKOTrack.Models
{
    public class StudentDashboardViewModel
    {
        public string DisplayName { get; set; } = string.Empty;

        public string FirstName { get; set; } = string.Empty;

        public StudentProfile? Profile { get; set; }

        public int OpenCount { get; set; }

        public int ClosingSoonCount { get; set; }

        public int ClosedCount { get; set; }

        public List<Scholarship> Deadlines { get; set; } = new();

        public List<Scholarship> Available { get; set; } = new();

        public int ActiveApplications { get; set; }

        public int ApprovedApplications { get; set; }

        public List<ScholarshipApplication> RecentApplications { get; set; } = new();

        public int SavedCount { get; set; }

        public StudentMatches Matches { get; set; } = new();

        public int EligibleCount { get; set; }

        public int PartialCount { get; set; }

        public List<Announcement> Announcements { get; set; } = new();
    }

    public class AdminDashboardViewModel
    {
        public string DisplayName { get; set; } = string.Empty;

        public int TotalScholarships { get; set; }
        public int OpenCount { get; set; }
        public int ClosingSoonCount { get; set; }
        public int ClosedCount { get; set; }

        public int StudentCount { get; set; }
        public int ProfileCount { get; set; }

        public int PendingApplications { get; set; }

        public int TotalApplications { get; set; }

        public int ApprovedApplications { get; set; }

        public int ApprovedScholars { get; set; }

        public List<ScholarshipApplication> ReviewQueue { get; set; } = new();

        public List<Announcement> LatestAnnouncements { get; set; } = new();

        public int AnnouncementCount { get; set; }

        public List<Scholarship> NeedsAttention { get; set; } = new();

        public List<Scholarship> Upcoming { get; set; } = new();
    }

    public class StudentRowViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? StudentNumber { get; set; }
        public string? Program { get; set; }
        public int? YearLevel { get; set; }
        public decimal? Gwa { get; set; }
        public bool HasProfile { get; set; }
        public int? StudentProfileId { get; set; }
        public string EnrollmentStatus { get; set; } = "Not Enrolled";
        public string? EnrolledSchoolYear { get; set; }
        public string? EnrolledSemester { get; set; }

    }
}
