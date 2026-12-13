using Microsoft.EntityFrameworkCore;
using AgriConnect.Officer.API.Data;
using AgriConnect.Officer.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpClient();

// Farmer API connection
builder.Services.AddHttpClient<FarmerApiService>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiSettings:FarmerApiUrl"]!);
});

// Supplier API connection
builder.Services.AddHttpClient<SupplierApiService>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiSettings:SupplierApiUrl"]!);
});

builder.Services.AddOpenApi();

builder.Services.AddDbContext<OfficerDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("OfficerConnection")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();