using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Tires;

public class IndexModel : PageModel
{
    private readonly AppDb _db;
    public IndexModel(AppDb db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }

    /// <summary>1 = سيارات، 2 = مقطورات، 0 = الكل.</summary>
    [BindProperty(SupportsGet = true)] public int Kind { get; set; } = (int)VehicleKind.Car;

    /// <summary>كلمة سر تعديل سريل الكاوتش.</summary>
    [BindProperty] public string? Password { get; set; }

    [BindProperty] public List<TireRowInput> Tires { get; set; } = new();

    public List<Row> Rows { get; set; } = new();

    public int WithSerial => Rows.Count(r => !string.IsNullOrWhiteSpace(r.Tire.SerialNo));
    public int Cars => Rows.Where(r => r.Car != null).Select(r => r.Car!.Id).Distinct().Count();
    public int Trailers => Rows.Where(r => r.Trailer != null).Select(r => r.Trailer!.Id).Distinct().Count();

    public class TireRowInput
    {
        public int Id { get; set; }
        public string? SerialNo { get; set; }
    }

    public record Row(VehicleTire Tire, Vehicle? Car, Vehicle? Trailer);

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!AppAuth.Check(Password))
        {
            TempData["Error"] = "رقم السريل مقفول — لازم كلمة السر 1425 عشان تعدّله.";
            return RedirectToPage("Index", new { Kind, Q });
        }

        var posted = Tires
            .Where(t => t.Id > 0)
            .GroupBy(t => t.Id)
            .ToDictionary(g => g.Key, g => g.First());

        var ids = posted.Keys.ToList();
        var tires = await _db.VehicleTires.Where(t => ids.Contains(t.Id)).ToListAsync();

        var saved = 0;
        foreach (var tire in tires)
        {
            if (!posted.TryGetValue(tire.Id, out var input)) continue;

            var serial = string.IsNullOrWhiteSpace(input.SerialNo) ? null : input.SerialNo.Trim();
            if (serial == tire.SerialNo) continue;

            tire.SerialNo = serial;
            tire.UpdatedAt = DateTime.Now;
            saved++;
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = saved == 0
            ? "مفيش تغييرات في سريل الكاوتش."
            : $"تم حفظ سريل {saved} إطار.";
        return RedirectToPage("Index", new { Kind, Q });
    }

    private async Task LoadAsync()
    {
        var pairs = await PairsAsync();

        var reverse = new Dictionary<int, int>();
        foreach (var pair in pairs) reverse[pair.Value] = pair.Key;

        var query = _db.VehicleTires.Include(t => t.Vehicle).AsQueryable();

        if (Kind is (int)VehicleKind.Car or (int)VehicleKind.Trailer)
            query = query.Where(t => t.Vehicle.Kind == (VehicleKind)Kind);

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            query = query.Where(t =>
                (t.SerialNo != null && t.SerialNo.Contains(term)) ||
                t.Position.Contains(term) ||
                t.Vehicle.PlateNo.Contains(term) ||
                (t.Vehicle.Code != null && t.Vehicle.Code.Contains(term)));
        }

        var tires = await query
            .OrderBy(t => t.Vehicle.Kind)
            .ThenBy(t => t.Vehicle.Code)
            .ThenBy(t => t.Vehicle.PlateNo)
            .ThenBy(t => t.SortOrder)
            .ToListAsync();

        var pairedIds = pairs.Values.Concat(reverse.Keys).Distinct().ToList();
        var paired = await _db.Vehicles
            .Where(v => pairedIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id);

        Rows = tires.Select(t =>
        {
            Vehicle? car = null;
            Vehicle? trailer = null;

            if (t.Vehicle.Kind == VehicleKind.Car)
            {
                car = t.Vehicle;
                if (pairs.TryGetValue(t.VehicleId, out var trailerId) && paired.TryGetValue(trailerId, out var tr))
                    trailer = tr;
            }
            else if (t.Vehicle.Kind == VehicleKind.Trailer)
            {
                trailer = t.Vehicle;
                if (reverse.TryGetValue(t.VehicleId, out var carId) && paired.TryGetValue(carId, out var cr))
                    car = cr;
            }
            else
            {
                car = t.Vehicle;
            }

            return new Row(t, car, trailer);
        }).ToList();
    }

    /// <summary>ربط كل عربية بمقطورتها: من جدول الربط، وآخر تسليم فيه مقطورة بياخد الأولوية.</summary>
    private async Task<Dictionary<int, int>> PairsAsync()
    {
        var pairs = await _db.VehiclePairs
            .Select(p => new { p.CarId, p.TrailerId })
            .ToListAsync();

        var map = pairs
            .GroupBy(p => p.CarId)
            .ToDictionary(g => g.Key, g => g.Last().TrailerId);

        var departures = await _db.Departures
            .Where(d => d.TrailerId != null)
            .OrderBy(d => d.DepartedAt)
            .Select(d => new { d.VehicleId, TrailerId = d.TrailerId!.Value })
            .ToListAsync();

        foreach (var d in departures) map[d.VehicleId] = d.TrailerId;

        return map;
    }
}
