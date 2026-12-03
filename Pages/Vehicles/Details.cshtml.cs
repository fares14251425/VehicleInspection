using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public class DetailsModel : PageModel
{
    private readonly AppDb _db;
    public DetailsModel(AppDb db) => _db = db;

    public Vehicle V { get; set; } = null!;
    public List<Departure> LoadedCars { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var v = await _db.Vehicles
            .Include(x => x.Departures).ThenInclude(d => d.Trailer)
            .Include(x => x.Departures).ThenInclude(d => d.Items).ThenInclude(i => i.ReceivableItem)
            .Include(x => x.Tires)
            .Include(x => x.OdometerReadings)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();
        V = v;

        if (v.Kind == VehicleKind.Trailer)
        {
            LoadedCars = await _db.Departures
                .Include(d => d.Vehicle)
                .Where(d => d.TrailerId == id)
                .OrderByDescending(d => d.DepartedAt)
                .ToListAsync();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var v = await _db.Vehicles.FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        var linked = await _db.Departures.CountAsync(d => d.VehicleId == id || d.TrailerId == id);
        if (linked > 0)
        {
            TempData["Error"] =
                $"مش ممكن نحذف {v.PlateNo} لأن عليها {linked} سجل تسليم. امسح سجلات التسليم الأول وبعدها احذفها.";
            return RedirectToPage("Details", new { id });
        }

        _db.Vehicles.Remove(v);
        await _db.SaveChangesAsync();
        TempData["Message"] = $"تم حذف {v.PlateNo} نهائيًا.";
        return RedirectToPage(v.Kind == VehicleKind.Car ? "Cars" : "Trailers");
    }
}
