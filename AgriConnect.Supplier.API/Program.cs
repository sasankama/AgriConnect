using Microsoft.EntityFrameworkCore;
using AgriConnect.Supplier.API.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<SupplierDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("SupplierConnection")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();