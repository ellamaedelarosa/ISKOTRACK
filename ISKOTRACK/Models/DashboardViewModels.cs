namespace ISKOTrack.Models
{
    // What the student Dashboard page shows. Filled in by DashboardController.
    public class StudentDashboardViewModel
    {
        public string DisplayName { get; set; } = string.Empty;

        // "Maria" in "Welcome back, Maria"
        public string FirstName { get; set; } = string.Empty;

        // null when the student has not created a profile yet
        public StudentProfile? Profile { get; set; }

        // scholarships that are not closed yet
        public int OpenCount { get; set; }

        // scholarships whose deadline is within the next 7 days
        public int ClosingSoonCount { get; set; }

        // scholarships whose deadline has passed
        public int ClosedCount { get; set; }

        // open scholarships, nearest deadline first
        public List<Scholarship> Deadlines { get; set; } = new();

        // open scholarships, newest first
        public List<Scholarship> Available { get; set; } = new();

        // applications not yet decided (Submitted or Under Review)
        public int ActiveApplications { get; set; }

        public int ApprovedApplications { get; set; }

        // the student's latest applications, newest first
        public List<ScholarshipApplication> RecentApplications { get; set; } = new();

        // scholarships the student saved for later
        public int SavedCount { get; set; }

        // how the student's profile matches the open scholarships (HasProfile is false without a profile)
        public StudentMatches Matches { get; set; } = new();

        // open scholarships the student is eligible for, and ones that are only partially eligible
        public int EligibleCount { get; set; }

        public int PartialCount { get; set; }

        // the three newest announcements
        public List<Announcement> Announcements { get; set; } = new();
    }

    // What the admin Dashboard page shows. Filled in by DashboardController.
    public class AdminDashboardViewModel
    {
        public string DisplayName { get; set; } = string.Empty;

        public int TotalScholarships { get; set; }
        public int OpenCount { get; set; }
        public int ClosingSoonCount { get; set; }
        public int ClosedCount { get; set; }

        public int StudentCount { get; set; }
        public int ProfileCount { get; set; }

        // applications with the Pending status (stored as "Submitted")
        public int PendingApplications { get; set; }

        public int TotalApplications { get; set; }

        public int ApprovedApplications { get; set; }

        // students with at least one approved application
        public int ApprovedScholars { get; set; }

        // the oldest applications waiting for a decision (Pending or Under Review)
        public List<ScholarshipApplication> ReviewQueue { get; set; } = new();

        // the three newest announcements, and how many there are in total
        public List<Announcement> LatestAnnouncements { get; set; } = new();

        public int AnnouncementCount { get; set; }

        // open scholarships with a deadline in the next 7 days, nearest first
        public List<Scholarship> NeedsAttention { get; set; } = new();

        // the next few deadlines, nearest first
        public List<Scholarship> Upcoming { get; set; } = new();
    }

    // One line of the admin Students page.
    public class StudentRowViewModel
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? StudentNumber { get; set; }
        public string? Program { get; set; }
        public int? YearLevel { get; set; }
        public decimal? Gwa { get; set; }
        public bool HasProfile { get; set; }
    }
}
