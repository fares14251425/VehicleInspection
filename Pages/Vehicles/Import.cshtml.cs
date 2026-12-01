using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public class ImportModel : PageModel
{
    private readonly AppDb _db;
    public ImportModel(AppDb db) => _db = db;

    [BindProperty] public VehicleKind Kind { get; set; } = VehicleKind.Car;
    [BindProperty] public string? Text { get; set; }
    [BindProperty] public bool ClearPlaceholders { get; set; } = true;
    public string? Message { get; set; }

    public void OnGet() { }

    public async Task OnPostAsync()
    {
        var kind = Kind;
        var plates = (Text ?? "")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct()
            .ToList();

        int removed = 0;
        if (ClearPlaceholders)
        {
            var prefix = kind == VehicleKind.Car ? "سيارة-" : "مقطورة-";
            var placeholders = await _db.Vehicles
                .Where(v => v.Kind == kind && v.PlateNo.StartsWith(prefix) && !v.Departures.Any())
                .ToListAsync();
            _db.Vehicles.RemoveRange(placeholders);
            removed = placeholders.Count;
            await _db.SaveChangesAsync();
        }

        var existing = (await _db.Vehicles.Where(v => v.Kind == kind).Select(v => v.PlateNo).ToListAsync()).ToHashSet();
        int added = 0;
        foreach (var p in plates)
        {
            if (existing.Add(p))
            {
                _db.Vehicles.Add(new Vehicle { Kind = kind, PlateNo = p });
                added++;
            }
        }
        await _db.SaveChangesAsync();
        Message = $"اتضاف {added} رقم، واتمسح {removed} رقم مؤقت.";
    }
}
