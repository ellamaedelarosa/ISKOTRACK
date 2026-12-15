using System.Globalization;
using ISKOTrack.Data;
using Microsoft.EntityFrameworkCore;

namespace ISKOTrack.Models
{
    public enum MatchLevel
    {
        Eligible,
        Partial,
        NotEligible
    }

    public class CriterionCheck
    {
        public EligibilityCriterion Criterion { get; set; } = new();

        public bool Passed { get; set; }

        public string Text { get; set; } = string.Empty;
    }

    public class ScholarshipMatch
    {
        public MatchLevel Level { get; set; } = MatchLevel.Eligible;

        public List<CriterionCheck> Checks { get; set; } = new();
    }

    public class StudentMatches
    {
        public bool HasProfile { get; set; }

        public Dictionary<int, ScholarshipMatch> ByScholarship { get; set; } = new();

        public ScholarshipMatch? For(int scholarshipId)
        {
            return ByScholarship.TryGetValue(scholarshipId, out var match) ? match : null;
        }
    }

    public static class EligibilityMatcher
    {
        public static string FieldLabel(string field)
        {
            return field switch
            {
                "Gwa" => "GWA",
                "College" => "College",
                "YearLevel" => "Year level",
                "IncomeBracket" => "Annual household income",
                _ => field
            };
        }

        public static string Describe(EligibilityCriterion rule)
        {
            var value = rule.RequiredValue;

            switch (rule.Field)
            {
                case "Gwa":
                    return rule.Operator switch
                    {
                        "<=" => "GWA " + value + " or better",
                        ">=" => "GWA " + value + " or higher number",
                        _ => "GWA of " + value
                    };

                case "YearLevel":
                    return rule.Operator switch
                    {
                        "<=" => "Year level " + value + " or below",
                        ">=" => "Year level " + value + " or above",
                        _ => "Year level " + value
                    };

                default:
                    return FieldLabel(rule.Field) + ": " + value;
            }
        }

        public static ScholarshipMatch Evaluate(StudentProfile profile, IEnumerable<EligibilityCriterion> rules)
        {
            var match = new ScholarshipMatch();

            foreach (var rule in rules.OrderBy(item => item.Field))
            {
                match.Checks.Add(new CriterionCheck
                {
                    Criterion = rule,
                    Passed = IsMet(profile, rule),
                    Text = Describe(rule)
                });
            }

            if (match.Checks.Any(item => !item.Passed && item.Criterion.IsStrict))
            {
                match.Level = MatchLevel.NotEligible;
            }
            else if (match.Checks.Any(item => !item.Passed))
            {
                match.Level = MatchLevel.Partial;
            }
            else
            {
                match.Level = MatchLevel.Eligible;
            }

            return match;
        }

        private static bool IsMet(StudentProfile profile, EligibilityCriterion rule)
        {
            switch (rule.Field)
            {
                case "Gwa":
                    if (!decimal.TryParse(rule.RequiredValue, NumberStyles.Number, CultureInfo.InvariantCulture, out var gwa))
                    {
                        return false;
                    }
                    return Compare(profile.Gwa.CompareTo(gwa), rule.Operator);

                case "YearLevel":
                    if (!int.TryParse(rule.RequiredValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year))
                    {
                        return false;
                    }
                    return Compare(profile.YearLevel.CompareTo(year), rule.Operator);

                case "College":
                    return string.Equals(
                        (profile.College ?? string.Empty).Trim(),
                        rule.RequiredValue.Trim(),
                        StringComparison.OrdinalIgnoreCase);

                case "IncomeBracket":
                    return string.Equals(
                        (profile.IncomeBracket ?? string.Empty).Trim(),
                        rule.RequiredValue.Trim(),
                        StringComparison.OrdinalIgnoreCase);

                default:
                    return false;
            }
        }

        private static bool Compare(int order, string op)
        {
            return op switch
            {
                "<=" => order <= 0,
                ">=" => order >= 0,
                _ => order == 0
            };
        }

        public static async Task<StudentMatches> LoadAsync(
            ApplicationDbContext context,
            string? userId,
            IEnumerable<int> scholarshipIds)
        {
            var result = new StudentMatches();

            if (string.IsNullOrEmpty(userId))
            {
                return result;
            }

            var profile = await context.StudentProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.UserId == userId);

            if (profile == null)
            {
                return result;
            }

            result.HasProfile = true;

            var ids = scholarshipIds.Distinct().ToList();

            var rules = await context.EligibilityCriteria
                .AsNoTracking()
                .Where(item => ids.Contains(item.ScholarshipId))
                .ToListAsync();

            foreach (var id in ids)
            {
                result.ByScholarship[id] = Evaluate(
                    profile,
                    rules.Where(item => item.ScholarshipId == id));
            }

            return result;
        }
    }
}
