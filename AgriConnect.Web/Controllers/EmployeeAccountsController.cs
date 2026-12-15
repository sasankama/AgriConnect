using System.Data;
using System.Security.Cryptography;
using AgriConnect.Web.Data;
using AgriConnect.Web.Models;
using AgriConnect.Web.Services;
using AgriConnect.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace AgriConnect.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class EmployeeAccountsController(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext,
    IEmployeeCredentialEmailSender credentialEmailSender,
    ILogger<EmployeeAccountsController> logger,
    IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var officers = await userManager.GetUsersInRoleAsync("Officer");
        var farmers = await userManager.GetUsersInRoleAsync("Farmer");
        var suppliers = await userManager.GetUsersInRoleAsync("Supplier");
        var query = search?.Trim();

        var model = new EmployeeAccountsViewModel
        {
            Search = query,
            Officers = CreateListItems(officers, "Officer", query, now),
            Farmers = CreateListItems(farmers, "Farmer", query, now),
            Suppliers = CreateListItems(suppliers, "Supplier", query, now)
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult CreateOfficer() => CreateView("Officer", new CreateEmployeeAccountViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CreateOfficer(CreateEmployeeAccountViewModel model, CancellationToken cancellationToken) =>
        CreateEmployeeAsync(model, "Officer", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SetStatus(string userId, bool activate, CancellationToken cancellationToken) =>
        SetAccountStatusAsync(userId, activate, "Officer", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SetFarmerStatus(string userId, bool activate, CancellationToken cancellationToken) =>
        SetAccountStatusAsync(userId, activate, "Farmer", cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> SetSupplierStatus(string userId, bool activate, CancellationToken cancellationToken) =>
        SetAccountStatusAsync(userId, activate, "Supplier", cancellationToken);

    private async Task<IActionResult> SetAccountStatusAsync(
        string userId,
        bool activate,
        string requiredRole,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return NotFound();
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count != 1 ||
            !roles.Contains(requiredRole, StringComparer.Ordinal) ||
            roles.Contains("Admin", StringComparer.Ordinal))
        {
            return NotFound();
        }

        user.LockoutEnabled = true;
        user.LockoutEnd = activate ? null : EmployeeAccountSecurity.DisabledLockoutEnd;
        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["EmployeeAccountsError"] = "The account status could not be changed. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        var stampResult = await userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            TempData["EmployeeAccountsError"] = "The account status could not be changed. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        await transaction.CommitAsync(cancellationToken);
        TempData["EmployeeAccountsMessage"] = activate
            ? $"{requiredRole} access has been activated."
            : $"{requiredRole} access has been deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> CreateEmployeeAsync(
        CreateEmployeeAccountViewModel model,
        string role,
        CancellationToken cancellationToken)
    {
        if (role != "Officer")
        {
            return NotFound();
        }

        ViewData["EmployeeRole"] = role;
        if (environment.IsDevelopment())
        {
            if (string.IsNullOrWhiteSpace(model.TemporaryPassword))
            {
                ModelState.AddModelError(nameof(model.TemporaryPassword),
                    "A temporary password is required for Development test account creation.");
            }
        }
        else if (!credentialEmailSender.IsConfigured)
        {
            ModelState.AddModelError(string.Empty,
                "Secure employee email delivery is not configured. Configure SMTP credentials on the server before creating accounts.");
        }

        if (!ModelState.IsValid)
        {
            model.TemporaryPassword = null;
            return View("Create", model);
        }

        var normalizedEmail = model.Email.Trim();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);

        if (await userManager.FindByEmailAsync(normalizedEmail) is not null)
        {
            await transaction.RollbackAsync(cancellationToken);
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            model.TemporaryPassword = null;
            return View("Create", model);
        }

        var temporaryPassword = environment.IsDevelopment()
            ? model.TemporaryPassword!
            : CreateTemporaryPassword();
        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = model.FullName.Trim(),
            LockoutEnabled = true,
            LockoutEnd = EmployeeAccountSecurity.DisabledLockoutEnd
        };

        var createResult = await userManager.CreateAsync(user, temporaryPassword);
        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            AddIdentityErrors(createResult);
            model.TemporaryPassword = null;
            return View("Create", model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return IdentityOperationFailed(model, role);
        }

        var claimResult = await userManager.AddClaimAsync(user, new System.Security.Claims.Claim(
            EmployeeAccountSecurity.MustChangePasswordClaimType,
            EmployeeAccountSecurity.MustChangePasswordClaimValue));
        if (!claimResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return IdentityOperationFailed(model, role);
        }

        await transaction.CommitAsync(cancellationToken);

        if (!environment.IsDevelopment())
        {
            var loginPath = "/Account/EmployeeLogin";
            try
            {
                await credentialEmailSender.SendInitialCredentialsAsync(
                    user, role, temporaryPassword, loginPath, cancellationToken);
            }
            catch (OperationCanceledException)
            {
            await RemoveUnissuedAccountAsync(user, CancellationToken.None);
            throw;
        }
            catch (SmtpException)
            {
                logger.LogError("Employee credential delivery failed; the temporary account will be removed or left disabled.");
                await RemoveUnissuedAccountAsync(user, CancellationToken.None);
                ModelState.AddModelError(string.Empty,
                    "The account credentials could not be delivered. The account was not issued; verify the server email configuration and try again.");
                return View("Create", model);
            }
            catch (InvalidOperationException)
            {
                logger.LogError("Employee credential delivery could not be started; the temporary account will be removed or left disabled.");
                await RemoveUnissuedAccountAsync(user, CancellationToken.None);
                ModelState.AddModelError(string.Empty,
                    "The account credentials could not be delivered. The account was not issued; verify the server email configuration and try again.");
                return View("Create", model);
            }
            catch (ArgumentException)
            {
                logger.LogError("Employee credential delivery configuration was invalid; the temporary account will be removed or left disabled.");
                await RemoveUnissuedAccountAsync(user, CancellationToken.None);
                ModelState.AddModelError(string.Empty,
                    "The account credentials could not be delivered. The account was not issued; verify the server email configuration and try again.");
                return View("Create", model);
            }
            catch (FormatException)
            {
                logger.LogError("Employee credential delivery configuration was invalid; the temporary account will be removed or left disabled.");
                await RemoveUnissuedAccountAsync(user, CancellationToken.None);
                ModelState.AddModelError(string.Empty,
                    "The account credentials could not be delivered. The account was not issued; verify the server email configuration and try again.");
                return View("Create", model);
            }
        }

        user.LockoutEnd = null;
        var activateResult = await userManager.UpdateAsync(user);
        if (!activateResult.Succeeded)
        {
            model.TemporaryPassword = null;
            logger.LogError("Employee credentials were delivered, but the account could not be activated.");
            ModelState.AddModelError(string.Empty,
                "Credentials were emailed, but the account could not be activated. An Admin must activate it from employee account management.");
            return View("Create", model);
        }

        TempData["EmployeeAccountsMessage"] = environment.IsDevelopment()
            ? $"The {role} test account was created and activated in Development without sending email."
            : $"The {role} account was created and temporary credentials were sent to the employee's email address.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult CreateView(string role, CreateEmployeeAccountViewModel model)
    {
        ViewData["EmployeeRole"] = role;
        return View("Create", model);
    }

    private IActionResult IdentityOperationFailed(CreateEmployeeAccountViewModel model, string role)
    {
        model.TemporaryPassword = null;
        ViewData["EmployeeRole"] = role;
        ModelState.AddModelError(string.Empty, "The employee account could not be assigned its required role. No account was issued; try again or contact support.");
        return View("Create", model);
    }

    private async Task RemoveUnissuedAccountAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        user.LockoutEnabled = true;
        user.LockoutEnd = EmployeeAccountSecurity.DisabledLockoutEnd;
        var disableResult = await userManager.UpdateAsync(user);
        if (!disableResult.Succeeded)
        {
            logger.LogCritical("An unissued employee account could not be disabled after credential delivery failed.");
            return;
        }

        var deleteResult = await userManager.DeleteAsync(user);
        if (!deleteResult.Succeeded)
        {
            logger.LogCritical("An unissued employee account could not be removed; it remains disabled.");
        }
    }

    private EmployeeAccountListItemViewModel[] CreateListItems(
        IList<ApplicationUser> users,
        string role,
        string? search,
        DateTimeOffset now)
    {
        var matches = users.Where(user =>
                string.IsNullOrEmpty(search) ||
                user.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (user.Email?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToArray();

        return matches.Select(user =>
        {
            var disabled = EmployeeAccountSecurity.IsAdministrativelyDisabled(user);
            var locked = EmployeeAccountSecurity.IsTemporarilyLocked(user, now);
            return new EmployeeAccountListItemViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = role,
                Status = disabled ? "Deactivated" : locked ? "Temporarily locked" : "Active",
                StatusAction = disabled || locked ? "Activate" : "Deactivate",
                IsDisabled = disabled,
                IsTemporarilyLocked = locked
            };
        }).ToArray();
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }

    private static string CreateTemporaryPassword() =>
        $"Agri!7{Convert.ToHexString(RandomNumberGenerator.GetBytes(32))}a";
}
