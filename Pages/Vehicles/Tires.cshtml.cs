using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public class TiresModel : PageModel
{
    private readonly AppDb _db;
    public TiresModel(AppDb db) => _db = db;

    public Vehicle V { get; set; } = null!;
    public List<TireLayout.Pos> Positions { get; set; } = new();

    [BindProperty]
    public List<TireInput> Tires { get; set; } = new();

    public class TireInput
    {
        public string Position { get; set; } = "";
        public string? SerialNo { get; set; }
        public string? Brand { get; set; }
        public string? Size { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var v = await _db.Vehicles
            .Include(x => x.Tires)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        V = v;
        Positions = TireLayout.For(v);
        Tires = Positions.Select(p =>
        {
            var t = v.Tires.FirstOrDefault(x => x.Position == p.Code);
            return new TireInput
            {
                Position = p.Code,
                SerialNo = t?.SerialNo,
                Brand = t?.Brand,
                Size = t?.Size
            };
        }).ToList();

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var v = await _db.Vehicles
            .Include(x => x.Tires)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        var positions = TireLayout.For(v);
        var posted = Tires
            .Where(t => !string.IsNullOrWhiteSpace(t.Position))
            .GroupBy(t => t.Position)
            .ToDictionary(g => g.Key, g => g.First());

        foreach (var p in positions)
        {
            var tire = v.Tires.FirstOrDefault(t => t.Position == p.Code);
            if (tire == null)
            {
                tire = new VehicleTire { VehicleId = v.Id, Position = p.Code };
                v.Tires.Add(tire);
            }

            tire.PositionLabel = p.Label;
            tire.Axle = p.Axle;
            tire.SortOrder = p.Order;

            if (posted.TryGetValue(p.Code, out var input))
            {
                tire.SerialNo = Clean(input.SerialNo);
                tire.Brand = Clean(input.Brand);
                tire.Size = Clean(input.Size);
                tire.UpdatedAt = DateTime.Now;
            }
        }

        // لو عدد المحاور اتغيّر، نشيل أي مواقع قديمة مش ضمن التوزيع الحالي.
        var allowed = positions.Select(p => p.Code).ToHashSet();
        foreach (var old in v.Tires.Where(t => !allowed.Contains(t.Position)).ToList())
            _db.VehicleTires.Remove(old);

        await _db.SaveChangesAsync();
        TempData["Message"] = $"تم حفظ أرقام كاوتش {v.PlateNo}.";
        return RedirectToPage("Details", new { id = v.Id });
    }

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Trim();
    }
}
