using AgriConnect.Admin.API.Data;
using AgriConnect.Admin.API.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AdminDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("AdminConnection")));

builder.Services.AddHttpClient("OfficerApi", client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiSettings:OfficerApiUrl"]!);

    client.DefaultRequestHeaders.Add(
        "X-Admin-Api-Key",
        builder.Configuration["ApiSettings:AdminApiKey"]);
});

builder.Services.AddScoped<OfficerApiService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();