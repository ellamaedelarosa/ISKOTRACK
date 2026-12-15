namespace ISKOTrack.Models;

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
