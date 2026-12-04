using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Odometer;

public class IndexModel : PageModel
{
    private readonly AppDb _db;
    public IndexModel(AppDb db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }

    /// <summary>1 = سيارات، 2 = مقطورات، 0 = الكل.</summary>
    [BindProperty(SupportsGet = true)] public int Kind { get; set; } = (int)VehicleKind.Car;

    [BindProperty] public DateTime ReadingDate { get; set; } = DateTime.Today;

    [BindProperty] public string? Note { get; set; }

    public List<Row> Rows { get; set; } = new();

    public int WithReadings => Rows.Count(r => r.Latest != null);
    public int Averaged => Rows.Count(r => r.Diff != null);
    public long TotalDiff => Rows.Where(r => r.Diff != null).Sum(r => r.Diff!.Value);
    public long? AverageDiff => Averaged == 0 ? null : (long)Math.Round(TotalDiff / (double)Averaged);

    public record Row(Vehicle Vehicle, OdometerReading? Latest, OdometerReading? Previous, int Count)
    {
        public long? Diff => Latest != null && Previous != null ? Latest.Value - Previous.Value : null;

        public int? Days => Latest != null && Previous != null
            ? Math.Max(1, (Latest.ReadingDate.Date - Previous.ReadingDate.Date).Days)
            : null;

        public long? PerDay => Diff is long diff && Days is int days
            ? (long)Math.Round(diff / (double)days)
            : null;
    }

    public async Task OnGetAsync()
    {
        ReadingDate = DateTime.Today;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        var date = ReadingDate == default ? DateTime.Today : ReadingDate.Date;
        ReadingDate = date;

        if (date > DateTime.Today.AddDays(1))
            ModelState.AddModelError(nameof(ReadingDate), "تاريخ القراءة في المستقبل — راجع التاريخ.");

        var entries = new List<(int VehicleId, long Value)>();
        if (Request.HasFormContentType)
        {
            var form = await Request.ReadFormAsync();
            foreach (var key in form.Keys)
            {
                if (!key.StartsWith("Values[", StringComparison.Ordinal) || !key.EndsWith(']')) continue;
                if (!int.TryParse(key[7..^1], out var vehicleId)) continue;

                var raw = form[key].ToString().Trim();
                if (!long.TryParse(raw, out var value) || value <= 0) continue;
                entries.Add((vehicleId, value));
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        if (entries.Count == 0)
        {
            TempData["Error"] = "مفيش ولا قراءة عدّاد مكتوبة — اكتب قراءة واحدة على الأقل الأول.";
            return RedirectToPage("Index", new { Kind, Q });
        }

        var ids = entries.Select(e => e.VehicleId).Distinct().ToList();
        var existing = await _db.OdometerReadings
            .Where(r => ids.Contains(r.VehicleId) && r.ReadingDate == date)
            .ToListAsync();

        var clean = string.IsNullOrWhiteSpace(Note) ? null : Note.Trim();
        foreach (var (vehicleId, value) in entries)
        {
            var row = existing.FirstOrDefault(r => r.VehicleId == vehicleId);
            if (row != null)
            {
                row.Value = value;
                row.CreatedAt = DateTime.Now;
                if (clean != null) row.Note = clean;
            }
            else
            {
                _db.OdometerReadings.Add(new OdometerReading
                {
                    VehicleId = vehicleId,
                    ReadingDate = date,
                    Value = value,
                    Note = clean,
                    CreatedAt = DateTime.Now
                });
            }
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = $"تم حفظ {entries.Count} قراءة عدّاد بتاريخ {date:dd/MM/yyyy}.";
        return RedirectToPage("Index", new { Kind, Q });
    }

    public async Task<IActionResult> OnGetExportAsync(string? q, int kind)
    {
        Q = q;
        Kind = kind;
        await LoadAsync();

        // نفس تصميم ملف العدادات: كود السيارة في الأول، والتواريخ في الأعمدة، وقراءة كل تاريخ في خانتها.
        var dates = Rows
            .SelectMany(r => r.Vehicle.OdometerReadings.Select(x => x.ReadingDate.Date))
            .Distinct()
            .OrderBy(d => d)
            .ToList();

        var cells = new List<Xlsx.Cell>
        {
            new(1, 1, "كود السياره", null, Xlsx.StyleHeader)
        };

        for (var i = 0; i < dates.Count; i++)
            cells.Add(new Xlsx.Cell(1, i + 2, dates[i].ToString("dd/MM/yyyy"), null, Xlsx.StyleHeader));

        var row = 2;
        var next = 0;
        foreach (var r in Rows)
        {
            var vehicleLabel = string.IsNullOrWhiteSpace(r.Vehicle.Code)
                ? r.Vehicle.PlateNo
                : $"{r.Vehicle.Code}   {r.Vehicle.PlateNo}";

            cells.Add(new Xlsx.Cell(row, 1, vehicleLabel, null, Xlsx.StyleVehicle));

            var byDate = r.Vehicle.OdometerReadings
                .GroupBy(x => x.ReadingDate.Date)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Id).First().Value);

            for (var i = 0; i < dates.Count; i++)
            {
                if (!byDate.TryGetValue(dates[i], out var value)) continue;
                cells.Add(new Xlsx.Cell(row, i + 2, null, value, Xlsx.DataStyle(next++)));
            }

            row++;
        }

        var bytes = Xlsx.Build("العدادات", cells, dates.Count + 1);
        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"odometers-{DateTime.Today:yyyy-MM-dd}.xlsx");
    }

    private async Task LoadAsync()
    {
        var query = _db.Vehicles.Include(v => v.OdometerReadings).AsQueryable();

        if (Kind is (int)VehicleKind.Car or (int)VehicleKind.Trailer)
            query = query.Where(v => v.Kind == (VehicleKind)Kind);

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            query = query.Where(v =>
                v.PlateNo.Contains(term) || (v.Code != null && v.Code.Contains(term)));
        }

        var vehicles = await query.OrderBy(v => v.Kind).ThenBy(v => v.PlateNo).ToListAsync();

        Rows = vehicles.Select(v =>
        {
            var all = v.OdometerReadings
                .OrderByDescending(r => r.ReadingDate)
                .ThenByDescending(r => r.Id)
                .ToList();
            return new Row(v, all.FirstOrDefault(), all.Skip(1).FirstOrDefault(), all.Count);
        }).ToList();
    }
}
