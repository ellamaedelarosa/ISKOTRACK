namespace ISKOTrack.Models
{
    public record CollegeOption(string Code, string Label);

    public static class FormRules
    {
        public const string NamePattern =
            @"^[A-Za-zÀ-ÖØ-öø-ÿ][A-Za-zÀ-ÖØ-öø-ÿ .\-]*$";

        public const string NameMessage =
            "Use letters, spaces, periods and hyphens only.";

        public const int FullNameMax = 100;

        public const string EmailPattern = @"^[^\s@]+@[^\s@]+\.[^\s@]+$";

        public const string EmailMessage =
            "Enter a valid email address, e.g. name@example.com.";

        public const int PasswordMin = 8;

        public const string PasswordPattern =
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).*$";

        public const string PasswordLengthMessage =
            "Password must be at least 8 characters.";

        public const string PasswordPatternMessage =
            "Use an uppercase letter, a lowercase letter, a number and a symbol.";

        public const string PasswordHint =
            "Password: at least 8 characters with uppercase, lowercase, number and symbol.";

        public const int ProgramMax = 100;

        public const int YearLevelMin = 1;
        public const int YearLevelMax = 5;

        public static readonly int[] YearLevels = { 1, 2, 3, 4, 5 };

        public static readonly string[] Campuses =
        {
            "Sta. Mesa",
            "Taguig",
            "Quezon City",
            "San Juan City",
            "Parañaque City",
            "Bataan",
            "Biñan",
            "Bansud",
            "Cabiao",
            "Calauan",
            "General Luna",
            "Lopez",
            "Maragondon",
            "Mulanay",
            "Pulilan",
            "Ragay",
            "Sablayan",
            "San Pedro",
            "Santa Maria",
            "Sta. Rosa",
            "Sto. Tomas",
            "Unisan"
        };

        public static readonly CollegeOption[] Colleges =
        {
            new("CAF", "CAF – College of Accountancy and Finance"),
            new("CADBE", "CADBE – College of Architecture, Design and the Built Environment"),
            new("CAL", "CAL – College of Arts and Letters"),
            new("CBA", "CBA – College of Business Administration"),
            new("CCIS", "CCIS – College of Computer and Information Sciences"),
            new("CE", "CE – College of Engineering"),
            new("CEA", "CEA – College of Engineering and Architecture"),
            new("CHK", "CHK – College of Human Kinetics"),
            new("CL", "CL – College of Law"),
            new("COC", "COC – College of Communication"),
            new("COED", "COED – College of Education"),
            new("CPSPA", "CPSPA – College of Political Science and Public Administration"),
            new("CS", "CS – College of Science"),
            new("CSSD", "CSSD – College of Social Sciences and Development"),
            new("CTHTM", "CTHTM – College of Tourism, Hospitality and Transportation Management"),
            new("ITECH", "ITECH – Institute of Technology")
        };

        public static readonly string[] IncomeBrackets =
        {
            "Below PHP 100,000",
            "PHP 100,000 - 150,000",
            "PHP 150,000 - 300,000",
            "PHP 300,000 - 500,000",
            "Above PHP 500,000"
        };

        public const int ScholarshipTitleMax = 150;
        public const int ProviderMax = 100;

        public const int RequirementNameMax = 200;

        public const int MaxFileBytes = 5 * 1024 * 1024;

        public static readonly (string Value, string Label)[] FileTypeChoices =
        {
            ("pdf,jpg,png", "PDF, JPG or PNG"),
            ("pdf", "PDF only"),
            ("jpg,png", "JPG or PNG")
        };

        public static readonly (int Bytes, string Label)[] FileSizeChoices =
        {
            (1 * 1024 * 1024, "1 MB"),
            (2 * 1024 * 1024, "2 MB"),
            (5 * 1024 * 1024, "5 MB")
        };

        public static string FileTypesText(string? types)
        {
            if (string.IsNullOrWhiteSpace(types))
            {
                return "PDF, JPG, PNG";
            }

            return string.Join(", ", types
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(item => item.Trim().TrimStart('.').ToUpperInvariant()));
        }

        public static string FileSizeText(int? bytes)
        {
            if (bytes == null || bytes <= 0)
            {
                return "5 MB";
            }

            if (bytes >= 1024 * 1024)
            {
                return (bytes.Value / (1024.0 * 1024.0)).ToString("0.#") + " MB";
            }

            if (bytes >= 1024)
            {
                return (bytes.Value / 1024.0).ToString("0.#") + " KB";
            }

            return bytes + " bytes";
        }

        public const int AnnouncementTitleMax = 200;

        public const int RemarksMax = 1000;

        public static string StatusLabel(string? status)
        {
            return status == ApplicationStatuses.Submitted ? "Pending" : status ?? string.Empty;
        }
    }
}
