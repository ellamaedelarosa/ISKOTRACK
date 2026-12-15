namespace ISKOTrack.Models;

public record ReportCount(string Label, int Count);

public class ScholarshipReportRow
{
    public int ScholarshipId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Pending { get; set; }
    public int UnderReview { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int Withdrawn { get; set; }

    public double? ApprovalRate
    {
        get
        {
            var decided = Approved + Rejected;
            return decided == 0 ? null : Approved * 100.0 / decided;
        }
    }
}

public class ReportViewModel
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? ScholarshipId { get; set; }

    public List<KeyValuePair<int, string>> ScholarshipOptions { get; set; } = new();

    public int Total { get; set; }
    public int Pending { get; set; }
    public int UnderReview { get; set; }
    public int Approved { get; set; }
    public int Rejected { get; set; }
    public int Withdrawn { get; set; }

    public double? ApprovalRate { get; set; }
    public double? AverageDaysToDecision { get; set; }
    public int UniqueApplicants { get; set; }
    public int ApprovedScholars { get; set; }

    public int RegisteredStudents { get; set; }
    public int CompletedProfiles { get; set; }

    public string MonthlyTitle { get; set; } = "Applications per month";

    public List<ScholarshipReportRow> ByScholarship { get; set; } = new();
    public List<ReportCount> ByStatus { get; set; } = new();
    public List<ReportCount> ByMonth { get; set; } = new();
    public List<ReportCount> ByCollege { get; set; } = new();
    public List<ReportCount> ByCampus { get; set; } = new();
    public List<ReportCount> ByYearLevel { get; set; } = new();
}
