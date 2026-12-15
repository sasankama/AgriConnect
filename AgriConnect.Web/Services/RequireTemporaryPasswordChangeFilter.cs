using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AgriConnect.Web.Services;

public sealed class RequireTemporaryPasswordChangeFilter : IAsyncActionFilter
{
    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        var mustChangePassword = user.HasClaim(
            EmployeeAccountSecurity.MustChangePasswordClaimType,
            EmployeeAccountSecurity.MustChangePasswordClaimValue);
        var controller = Convert.ToString(context.RouteData.Values["controller"]);
        var action = Convert.ToString(context.RouteData.Values["action"]);
        var isAllowedAccountAction = string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase) &&
            (string.Equals(action, "ChangeTemporaryPassword", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase));

        if (user.Identity?.IsAuthenticated == true && mustChangePassword && !isAllowedAccountAction)
        {
            context.Result = new RedirectToActionResult("ChangeTemporaryPassword", "Account", null);
            return Task.CompletedTask;
        }

        return next();
    }
}
