using System;
using System.Collections.Generic;
using System.Linq;

namespace ISKOTrack.Models;

public static class ApplicationStatuses
{
    public const string Submitted = "Submitted";
    public const string UnderReview = "Under Review";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Withdrawn = "Withdrawn";

    private static readonly HashSet<string> AllowedStatuses =
        new(StringComparer.OrdinalIgnoreCase)
        {
            Submitted,
            UnderReview,
            Approved,
            Rejected,
            Withdrawn
        };

    public static bool IsValid(string? status)
    {
        return !string.IsNullOrWhiteSpace(status)
            && AllowedStatuses.Contains(status.Trim());
    }

    public static string Normalize(string status)
    {
        return AllowedStatuses.First(item =>
            string.Equals(item, status.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }
}