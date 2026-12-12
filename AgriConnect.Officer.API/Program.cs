using Microsoft.EntityFrameworkCore;
using AgriConnect.Officer.API.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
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