
using Microsoft.AspNetCore.Identity;

namespace AgriConnect.Web.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
    }
}
