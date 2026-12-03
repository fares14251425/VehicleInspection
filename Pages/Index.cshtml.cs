using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages;

public class DayStat
{
    public DateTime Day { get; init; }
    public int Count { get; init; }
}

public class IndexModel : PageModel
{
    private readonly AppDb _db;
    public IndexModel(AppDb db) => _db = db;

    public int Cars, Trailers, CarsOut, TrailersOut, NeedAttention, TodayOut;
    public List<DayStat> Week { get; set; } = new();
    public List<Departure> Recent { get; set; } = new();

    public async Task OnGetAsync()
    {
        Cars = await _db.Vehicles.CountAsync(v => v.Kind == VehicleKind.Car);
        Trailers = await _db.Vehicles.CountAsync(v => v.Kind == VehicleKind.Trailer);
        CarsOut = await _db.Vehicles.CountAsync(v => v.Kind == VehicleKind.Car && v.Departures.Any());
        TrailersOut = await _db.Vehicles.CountAsync(v => v.Kind == VehicleKind.Trailer && v.Departures.Any());
        NeedAttention = await _db.Departures.CountAsync(d => d.Condition == Condition.NeedsMaintenance || d.Condition == Condition.Damaged);

        var today = DateTime.Today;
        TodayOut = await _db.Departures.CountAsync(d => d.DepartedAt >= today);

        var since = today.AddDays(-6);
        var stamps = await _db.Departures
            .Where(d => d.DepartedAt >= since)
            .Select(d => d.DepartedAt)
            .ToListAsync();

        Week = Enumerable.Range(0, 7)
            .Select(i =>
            {
                var day = since.AddDays(i);
                return new DayStat
                {
                    Day = day,
                    Count = stamps.Count(s => s.Date == day)
                };
            })
            .ToList();

        Recent = await _db.Departures
            .Include(d => d.Vehicle)
            .Include(d => d.Trailer)
            .OrderByDescending(d => d.DepartedAt)
            .Take(6)
            .ToListAsync();
    }
}
