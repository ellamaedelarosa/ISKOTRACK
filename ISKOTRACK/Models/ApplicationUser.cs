using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using Microsoft.AspNetCore.Identity;

namespace ISKOTrack.Models
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(100)]
        public string? FirstName { get; set; }

        [StringLength(100)]
        public string? MiddleName { get; set; }

        [StringLength(100)]
        public string? LastName { get; set; }

        [NotMapped]
        public string FullName
        {
            get
            {
                return string.Join(
                    " ",
                    new[] { FirstName, MiddleName, LastName }
                        .Where(name => !string.IsNullOrWhiteSpace(name)));
            }
        }
    }
}