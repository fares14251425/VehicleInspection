using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Drivers;

public class IndexModel : PageModel
{
    private readonly AppDb _db;
    public IndexModel(AppDb db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }

    public List<Row> Rows { get; set; } = new();

    public int WithPhone => Rows.Count(r => !string.IsNullOrWhiteSpace(r.Phone));
    public int WithoutPhone => Rows.Count - WithPhone;
    public int DistinctCars => Rows.SelectMany(r => r.Cars).Select(v => v.Id).Distinct().Count();

    public record Row(string Name, string? Phone, List<Departure> Departures, List<Vehicle> Cars)
    {
        public int Count => Departures.Count;
        public Departure? Last => Departures.Count == 0 ? null : Departures.MaxBy(d => d.DepartedAt);
        public Vehicle? Current => Last?.Vehicle;
        public string CarsText => string.Join(" · ", Cars.Select(c => c.PlateNo));
    }

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostPhoneAsync(string name, string? phone)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "اسم السواق ناقص — جرّب تاني.";
            return RedirectToPage("Index", new { Q });
        }

        name = name.Trim();
        var clean = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (clean is { Length: > 30 }) clean = clean[..30];

        var rows = await _db.Departures.Where(d => d.DriverName == name).ToListAsync();
        foreach (var d in rows) d.DriverPhone = clean;
        await _db.SaveChangesAsync();

        TempData["Message"] = clean == null
            ? $"تم مسح رقم تليفون «{name}»."
            : $"تم حفظ رقم تليفون «{name}» على {rows.Count} تسليم.";
        return RedirectToPage("Index", new { Q });
    }

    public async Task<IActionResult> OnGetExportAsync(string? q)
    {
        Q = q;
        await LoadAsync();

        var sb = new StringBuilder();
        sb.AppendLine("السواق,تليفون السواق,العربية الحالية,كود العربية,عدد التسليمات,آخر تسليم,كل العربيات");
        foreach (var r in Rows)
        {
            var cols = new[]
            {
                r.Name,
                r.Phone,
                r.Current?.PlateNo,
                r.Current?.Code,
                r.Count.ToString(),
                r.Last?.DepartedAt.ToString("yyyy-MM-dd HH:mm"),
                r.CarsText
            };
            sb.AppendLine(string.Join(",", cols.Select(Escape)));
        }

        var encoding = new UTF8Encoding(true);
        var bytes = encoding.GetPreamble().Concat(encoding.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"drivers-{DateTime.Today:yyyy-MM-dd}.csv");
    }

    private static string Escape(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

    private async Task LoadAsync()
    {
        var departures = await _db.Departures
            .Include(d => d.Vehicle)
            .OrderByDescending(d => d.DepartedAt)
            .ToListAsync();

        var rows = departures
            .Where(d => !string.IsNullOrWhiteSpace(d.DriverName))
            .GroupBy(d => d.DriverName.Trim())
            .Select(g =>
            {
                var list = g.ToList();
                var phone = list
                    .Select(d => d.DriverPhone)
                    .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p));

                var cars = list
                    .Select(d => d.Vehicle)
                    .Where(v => v.Kind == VehicleKind.Car)
                    .GroupBy(v => v.Id)
                    .Select(c => c.First())
                    .ToList();

                return new Row(g.Key, phone, list, cars);
            });

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            rows = rows.Where(r =>
                r.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (r.Phone != null && r.Phone.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                r.Cars.Any(c =>
                    c.PlateNo.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (c.Code != null && c.Code.Contains(term, StringComparison.OrdinalIgnoreCase))));
        }

        Rows = rows
            .OrderByDescending(r => r.Last?.DepartedAt)
            .ThenBy(r => r.Name)
            .ToList();
    }
}
