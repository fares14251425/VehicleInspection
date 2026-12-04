using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public class TiresModel : PageModel
{
    private readonly AppDb _db;
    public TiresModel(AppDb db) => _db = db;

    /// <summary>كلمة السر اللي بتحل قفل رقم السريل.</summary>
    public const string SerialPassword = "1425";

    public Vehicle V { get; set; } = null!;
    public List<TireLayout.Pos> Positions { get; set; } = new();

    /// <summary>كلمة سر تعديل سريل الكاوتش (مطلوبة قبل أي تعديل على السريل).</summary>
    [BindProperty]
    public string? Password { get; set; }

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

        // رقم السريل مقفول: بيتعدّل بس بعد كلمة السر 1425، وباقي البيانات (الماركة والمقاس) عادية.
        var unlocked = string.Equals(Password?.Trim(), SerialPassword, StringComparison.Ordinal);

        foreach (var p in positions)
        {
            var tire = v.Tires.FirstOrDefault(t => t.Position == p.Code);
            var keptSerial = tire?.SerialNo;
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
                tire.SerialNo = unlocked ? Clean(input.SerialNo) : keptSerial;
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
        TempData["Message"] = unlocked
            ? $"تم حفظ أرقام كاوتش {v.PlateNo} — السريل كان مفتوح بكلمة السر."
            : $"تم حفظ ماركة ومقاس كاوتش {v.PlateNo}. رقم السريل مقفول — لازم كلمة السر 1425 عشان يتعدّل.";
        return RedirectToPage("Details", new { id = v.Id });
    }

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Trim();
    }
}
