
using System.Data;
using System.Security.Claims;
using AgriConnect.Web.Data;
using AgriConnect.Web.Models;
using AgriConnect.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("IdentityConnection")));

// ASP.NET Core Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.Configure<IdentityOptions>(options =>
{
    options.User.RequireUniqueEmail = true;
});
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});
builder.Services.AddScoped<RequireTemporaryPasswordChangeFilter>();
builder.Services.AddScoped<IEmployeeCredentialEmailSender, EmployeeCredentialEmailSender>();

// Server-side API clients.
builder.Services.AddHttpClient<FarmerApiReadClient>(client =>
{
    client.BaseAddress = new Uri(GetRequiredApiBaseAddress(builder.Configuration, "Farmer"));
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<SupplierApiReadClient>(client =>
{
    client.BaseAddress = new Uri(GetRequiredApiBaseAddress(builder.Configuration, "Supplier"));
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<OfficerApiReadClient>(client =>
{
    client.BaseAddress = new Uri(GetRequiredApiBaseAddress(builder.Configuration, "Officer"));
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<AdminApiReadClient>(client =>
{
    client.BaseAddress = new Uri(GetRequiredApiBaseAddress(builder.Configuration, "Admin"));
    client.Timeout = TimeSpan.FromSeconds(10);
});

// MVC
builder.Services.AddControllersWithViews(options =>
    options.Filters.AddService<RequireTemporaryPasswordChangeFilter>());

var app = builder.Build();

// Create default application roles
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    string[] roles = { "Farmer", "Supplier", "Officer", "Admin" };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not initialize the required '{role}' Identity role: {string.Join(", ", roleResult.Errors.Select(error => error.Code))}");
            }
        }
    }

    if (app.Environment.IsDevelopment())
    {
        var adminEmail = app.Configuration["InitialAdmin:Email"];
        var adminPassword = app.Configuration["InitialAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) != string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException(
                "Development initial Admin provisioning requires both InitialAdmin:Email and InitialAdmin:Password in User Secrets.");
        }

        if (!string.IsNullOrWhiteSpace(adminEmail))
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
            if (existingAdmin is null)
            {
                var user = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "AgriConnect Administrator",
                    LockoutEnabled = true
                };
                var createResult = await userManager.CreateAsync(user, adminPassword);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Development initial Admin provisioning failed during account creation: {string.Join(", ", createResult.Errors.Select(error => error.Code))}");
                }

                var roleResult = await userManager.AddToRoleAsync(user, "Admin");
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Development initial Admin provisioning failed during role assignment: {string.Join(", ", roleResult.Errors.Select(error => error.Code))}");
                }

                var claimResult = await userManager.AddClaimAsync(user, new Claim(
                    EmployeeAccountSecurity.MustChangePasswordClaimType,
                    EmployeeAccountSecurity.MustChangePasswordClaimValue));
                if (!claimResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Development initial Admin provisioning failed during security setup: {string.Join(", ", claimResult.Errors.Select(error => error.Code))}");
                }

                app.Logger.LogInformation("Development initial Admin account was provisioned; its password was not logged.");
            }
            else if (!await userManager.IsInRoleAsync(existingAdmin, "Admin"))
            {
                throw new InvalidOperationException(
                    "Development initial Admin provisioning found an existing account without the Admin role; it was not modified.");
            }
            else
            {
                app.Logger.LogInformation("Development initial Admin account already exists; its password and roles were not changed.");
            }

            await transaction.CommitAsync();
        }
        else
        {
            app.Logger.LogInformation("Development initial Admin provisioning was skipped because User Secrets are not configured.");
        }
    }
}

// Configure HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

static string GetRequiredApiBaseAddress(IConfiguration configuration, string apiName)
{
    var baseAddress = configuration[$"ApiServices:{apiName}"];
    if (!Uri.TryCreate(baseAddress, UriKind.Absolute, out var address) ||
        (address.Scheme != Uri.UriSchemeHttp && address.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException($"A valid ApiServices:{apiName} base address must be configured.");
    }

    return address.AbsoluteUri.EndsWith('/') ? address.AbsoluteUri : $"{address.AbsoluteUri}/";
}
