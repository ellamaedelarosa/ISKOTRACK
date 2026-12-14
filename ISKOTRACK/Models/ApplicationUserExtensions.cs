namespace ISKOTrack.Models
{
    // Small helpers the pages use to show a person the way they registered:
    // "Maria Santos", not "mariasantos@iskolarngbayan.pup.edu.ph".
    public static class ApplicationUserExtensions
    {
    
        public static string DisplayName(this ApplicationUser? user, bool isAdmin = false)
        {
            if (user != null)
            {
                var parts = new[] { user.FirstName, user.LastName }
                    .Where(part => !string.IsNullOrWhiteSpace(part))
                    .Select(part => part!.Trim());

                var name = string.Join(" ", parts);

                if (name.Length > 0)
                {
                    return name;
                }
            }

            if (isAdmin)
            {
                return "Administrator";
            }

            return user?.Email ?? user?.UserName ?? "Student";
        }

   
        public static string Initials(this ApplicationUser? user, bool isAdmin = false)
        {
            if (user != null
                && !string.IsNullOrWhiteSpace(user.FirstName)
                && !string.IsNullOrWhiteSpace(user.LastName))
            {
                var first = char.ToUpperInvariant(user.FirstName.Trim()[0]);
                var last = char.ToUpperInvariant(user.LastName.Trim()[0]);

                return $"{first}{last}";
            }

            var name = user.DisplayName(isAdmin);

            return name.Length > 0
                ? char.ToUpperInvariant(name[0]).ToString()
                : "?";
        }

     
        public static string? StudentNumber(this ApplicationUser? user)
        {
            var userName = user?.UserName;

            if (string.IsNullOrWhiteSpace(userName) || userName.Contains('@'))
            {
                return null;
            }

            return userName;
        }
    }
}
