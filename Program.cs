using Microsoft.EntityFrameworkCore;
using VehicleInspection;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddDbContext<AppDb>(o => o.UseSqlite("Data Source=inspection.db"));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    db.Database.EnsureCreated();
    Seed.Run(db);
}

app.UseStaticFiles();
app.UseRouting();
app.MapRazorPages();
app.Run();
