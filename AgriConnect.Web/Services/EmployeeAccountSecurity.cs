using AgriConnect.Web.Models;

namespace AgriConnect.Web.Services;

public static class EmployeeAccountSecurity
{
    public const string MustChangePasswordClaimType = "urn:agriconnect:must-change-password";
    public const string MustChangePasswordClaimValue = "true";
    public static DateTimeOffset DisabledLockoutEnd => DateTimeOffset.MaxValue;

    public static bool IsAdministrativelyDisabled(ApplicationUser user) =>
        user.LockoutEnd == DisabledLockoutEnd;

    public static bool IsTemporarilyLocked(ApplicationUser user, DateTimeOffset now) =>
        !IsAdministrativelyDisabled(user) &&
        user.LockoutEnabled &&
        user.LockoutEnd > now;

    public static bool IsActive(ApplicationUser user, DateTimeOffset now) =>
        !IsAdministrativelyDisabled(user) && !IsTemporarilyLocked(user, now);
}
