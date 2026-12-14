namespace ISKOTrack.Models;

public static class ApplicationDocumentStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static bool IsValid(string? status)
    {
        return status == Pending ||
               status == Approved ||
               status == Rejected;
    }

    public static string Normalize(string status)
    {
        return status.Trim() switch
        {
            Pending => Pending,
            Approved => Approved,
            Rejected => Rejected,
            _ => Pending
        };
    }
}