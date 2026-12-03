using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public class OdometerModel : PageModel
{
    private readonly AppDb _db;
    public OdometerModel(AppDb db) => _db = db;

    public Vehicle V { get; set; } = null!;
    public List<OdometerReading> Readings { get; set; } = new();
    public OdometerReading? Latest { get; set; }
    public OdometerReading? Previous { get; set; }
    public int TotalReadings { get; set; }

    [BindProperty]
    public DateTime ReadingDate { get; set; }
    [BindProperty]
    public long Value { get; set; }
    [BindProperty]
    public string? Note { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var v = await _db.Vehicles
            .Include(x => x.OdometerReadings)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        V = v;
        var all = v.OdometerReadings
            .OrderByDescending(r => r.ReadingDate)
            .ThenByDescending(r => r.Id)
            .ToList();

        TotalReadings = all.Count;
        Readings = all.Take(24).ToList();
        Latest = all.FirstOrDefault();
        Previous = all.Skip(1).FirstOrDefault();
        ReadingDate = DateTime.Today;
        Value = Latest?.Value ?? 0;
        return Page();
    }

    public async Task<IActionResult> OnPostAddAsync(int id)
    {
        var v = await _db.Vehicles.FirstOrDefaultAsync(x => x.Id == id);
        if (v == null) return NotFound();

        if (Value <= 0)
            ModelState.AddModelError(nameof(Value), "اكتب قراءة العدّاد بالأرقام.");
        if (ReadingDate == default)
            ModelState.AddModelError(nameof(ReadingDate), "اختار تاريخ القراءة.");

        if (!ModelState.IsValid)
            return await OnGetAsync(id);

        var date = ReadingDate.Date;
        var existing = await _db.OdometerReadings
            .FirstOrDefaultAsync(r => r.VehicleId == id && r.ReadingDate == date);

        if (existing != null)
        {
            existing.Value = Value;
            existing.Note = Clean(Note);
            existing.CreatedAt = DateTime.Now;
            TempData["Message"] = $"تم تحديث قراءة {date:dd/MM/yyyy} لـ {v.PlateNo}.";
        }
        else
        {
            _db.OdometerReadings.Add(new OdometerReading
            {
                VehicleId = id,
                ReadingDate = date,
                Value = Value,
                Note = Clean(Note),
                CreatedAt = DateTime.Now
            });
            TempData["Message"] = $"تمت إضافة قراءة العدّاد لـ {v.PlateNo} بتاريخ {date:dd/MM/yyyy}.";
        }

        await _db.SaveChangesAsync();
        return RedirectToPage("Odometer", new { id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, int readingId)
    {
        var reading = await _db.OdometerReadings
            .Include(r => r.Vehicle)
            .FirstOrDefaultAsync(r => r.Id == readingId && r.VehicleId == id);
        if (reading == null) return NotFound();

        _db.OdometerReadings.Remove(reading);
        await _db.SaveChangesAsync();
        TempData["Message"] = $"تم حذف قراءة {reading.ReadingDate:dd/MM/yyyy} من عدّاد {reading.Vehicle.PlateNo}.";
        return RedirectToPage("Odometer", new { id });
    }

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        return value.Trim();
    }
}
