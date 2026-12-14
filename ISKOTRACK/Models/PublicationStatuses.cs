namespace ISKOTrack.Models;

// Who can see a scholarship. Draft and Inactive are hidden from students; only Active ones are listed for them.
public static class PublicationStatuses
{
    public const string Draft = "Draft";
    public const string Active = "Active";
    public const string Inactive = "Inactive";

    public static readonly string[] All = { Draft, Active, Inactive };

    public static bool IsValid(string? status)
    {
        return status != null && All.Contains(status);
    }
}
