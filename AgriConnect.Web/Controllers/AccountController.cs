
using System.Data;
using AgriConnect.Web.Data;
using AgriConnect.Web.Models;
using AgriConnect.Web.Services;
using AgriConnect.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _dbContext;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDbContext dbContext)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _dbContext = dbContext;
        }

        // Registration
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (model.Role != "Farmer" && model.Role != "Supplier")
            {
                ModelState.AddModelError("Role",
                    "Only Farmer and Supplier registration is allowed.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName
            };

            var result = await _userManager.CreateAsync(
                user, model.Password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    user, model.Role);

                if (roleResult.Succeeded)
                {
                    await _signInManager.SignInAsync(user, false);
                    return RedirectToAction("Index", "Home");
                }

                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null) =>
            AuthenticateAsync(model, "Login", ["Farmer", "Supplier"], returnUrl);

        [AllowAnonymous]
        [HttpGet]
        public IActionResult EmployeeLogin() => View(new LoginViewModel());

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> EmployeeLogin(LoginViewModel model) =>
            AuthenticateAsync(model, "EmployeeLogin", ["Officer", "Admin"], null, redirectEmployeesToWorkspace: true);

        [AllowAnonymous]
        [HttpGet]
        [Route("Employee/AdminLogin")]
        [Route("Account/AdminLogin")]
        public IActionResult AdminLogin() => View("AdminLogin", new LoginViewModel());

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("Employee/AdminLogin")]
        [Route("Account/AdminLogin")]
        public Task<IActionResult> AdminLogin(LoginViewModel model) =>
            AuthenticateAsync(model, "AdminLogin", ["Admin"], null, redirectEmployeesToWorkspace: true);

        [AllowAnonymous]
        [HttpGet]
        [Route("Employee/OfficerLogin")]
        [Route("Account/OfficerLogin")]
        public IActionResult OfficerLogin() => View("OfficerLogin", new LoginViewModel());

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("Employee/OfficerLogin")]
        [Route("Account/OfficerLogin")]
        public Task<IActionResult> OfficerLogin(LoginViewModel model) =>
            AuthenticateAsync(model, "OfficerLogin", ["Officer"], null, redirectEmployeesToWorkspace: true);

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> ChangeTemporaryPassword()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
            {
                await _signInManager.SignOutAsync();
                return Challenge();
            }

            if (!await MustChangePasswordAsync(user))
            {
                return RedirectToDashboard(await _userManager.GetRolesAsync(user));
            }

            return View(new ChangeTemporaryPasswordViewModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeTemporaryPassword(
            ChangeTemporaryPasswordViewModel model,
            CancellationToken cancellationToken)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
            {
                await _signInManager.SignOutAsync();
                return Challenge();
            }

            if (!await MustChangePasswordAsync(user))
            {
                return RedirectToDashboard(await _userManager.GetRolesAsync(user));
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var changeResult = await _userManager.ChangePasswordAsync(
                user, model.CurrentPassword, model.NewPassword);
            if (!changeResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                foreach (var error in changeResult.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            var marker = (await _userManager.GetClaimsAsync(user)).FirstOrDefault(claim =>
                claim.Type == EmployeeAccountSecurity.MustChangePasswordClaimType &&
                claim.Value == EmployeeAccountSecurity.MustChangePasswordClaimValue);
            var removeResult = marker is null
                ? IdentityResult.Failed(new IdentityError { Description = "The password-change requirement was not found." })
                : await _userManager.RemoveClaimAsync(user, marker);

            if (!removeResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                ModelState.AddModelError(string.Empty,
                    "The password could not be updated. Please retry or contact an AgriConnect administrator.");
                return View(model);
            }

            await transaction.CommitAsync(cancellationToken);
            await _signInManager.RefreshSignInAsync(user);
            return RedirectToDashboard(await _userManager.GetRolesAsync(user));
        }

        private async Task<IActionResult> AuthenticateAsync(
            LoginViewModel model,
            string viewName,
            IReadOnlyList<string> allowedRoles,
            string? returnUrl,
            bool redirectEmployeesToWorkspace = false)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
            {
                return View(viewName, model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false);

            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(viewName, model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            var roles = user is null ? [] : await _userManager.GetRolesAsync(user);
            if (user is null || !allowedRoles.Any(roles.Contains))
            {
                await _signInManager.SignOutAsync();
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(viewName, model);
            }

            if (await MustChangePasswordAsync(user))
            {
                return RedirectToAction(nameof(ChangeTemporaryPassword));
            }

            if (redirectEmployeesToWorkspace)
            {
                if (roles.Contains("Admin", StringComparer.Ordinal))
                {
                    return RedirectToAction("Admin", "EmployeeDashboard");
                }

                if (roles.Contains("Officer", StringComparer.Ordinal))
                {
                    return RedirectToAction("Officer", "EmployeeDashboard");
                }
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToDashboard(roles);
        }

        private async Task<bool> MustChangePasswordAsync(ApplicationUser user)
        {
            var claims = await _userManager.GetClaimsAsync(user);
            return claims.Any(claim =>
                claim.Type == EmployeeAccountSecurity.MustChangePasswordClaimType &&
                claim.Value == EmployeeAccountSecurity.MustChangePasswordClaimValue);
        }

        private IActionResult RedirectToDashboard(IList<string> roles)
        {
            if (roles.Contains("Admin", StringComparer.Ordinal))
            {
                return RedirectToAction("Admin", "EmployeeDashboard");
            }

            if (roles.Contains("Officer", StringComparer.Ordinal))
            {
                return RedirectToAction("Officer", "EmployeeDashboard");
            }

            var dashboardAction = roles.Contains("Supplier", StringComparer.Ordinal) ? "Supplier"
                : roles.Contains("Farmer", StringComparer.Ordinal) ? "Farmer"
                : null;

            return dashboardAction is null
                ? RedirectToAction("Index", "Home")
                : RedirectToAction(dashboardAction, "Dashboard");
        }

        // Logout
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
            public async Task<IActionResult> Logout()
        {
            var employeeLogout = User.IsInRole("Admin") || User.IsInRole("Officer");
            await _signInManager.SignOutAsync();
            return employeeLogout
                ? RedirectToAction("EmployeeLogin", "Account")
                : RedirectToAction("Index", "Home");
        }
    }
}
