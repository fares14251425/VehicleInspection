using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages;

public class IndexModel : PageModel
{
    private readonly AppDb _db;
    public IndexModel(AppDb db) => _db = db;

    public int Cars, Trailers, CarsOut, TrailersOut, NeedAttention;

    public async Task OnGetAsync()
    {
        Cars = await _db.Vehicles.CountAsync(v => v.Kind == VehicleKind.Car);
        Trailers = await _db.Vehicles.CountAsync(v => v.Kind == VehicleKind.Trailer);
        CarsOut = await _db.Vehicles.CountAsync(v => v.Kind == VehicleKind.Car && v.Departures.Any());
        TrailersOut = await _db.Vehicles.CountAsync(v => v.Kind == VehicleKind.Trailer && v.Departures.Any());
        NeedAttention = await _db.Departures.CountAsync(d => d.Condition == Condition.NeedsMaintenance || d.Condition == Condition.Damaged);
    }
}
