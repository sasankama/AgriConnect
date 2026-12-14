
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AgriConnect.Web.Data;
using AgriConnect.Web.Models;
using AgriConnect.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Database connection
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("IdentityConnection")));

// ASP.NET Core Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// Server-side, read-only API clients.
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
builder.Services.AddControllersWithViews();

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
            await roleManager.CreateAsync(new IdentityRole(role));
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
