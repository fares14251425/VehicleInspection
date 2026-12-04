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
        public Vehicle? Current => Last?.Vehicle ?? Cars.FirstOrDefault();
        public string CarsText => string.Join(" · ", Cars.Select(c => c.Code ?? c.PlateNo));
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
        if (clean is { Length: > 60 }) clean = clean[..60];

        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.Name == name);
        if (driver == null)
        {
            driver = new Driver { Name = name };
            _db.Drivers.Add(driver);
        }
        driver.Phone = clean;

        var rows = await _db.Departures.Where(d => d.DriverName == name).ToListAsync();
        foreach (var d in rows) d.DriverPhone = clean;

        await _db.SaveChangesAsync();

        TempData["Message"] = clean == null
            ? $"تم مسح رقم تليفون «{name}»."
            : $"تم حفظ رقم تليفون «{name}».";
        return RedirectToPage("Index", new { Q });
    }

    public async Task<IActionResult> OnGetExportAsync(string? q)
    {
        Q = q;
        await LoadAsync();

        var sb = new StringBuilder();
        sb.AppendLine("السواق,تليفون السواق,العربيات,عدد التسليمات,آخر تسليم");
        foreach (var r in Rows)
        {
            var cols = new[]
            {
                r.Name,
                r.Phone,
                r.CarsText,
                r.Count.ToString(),
                r.Last?.DepartedAt.ToString("yyyy-MM-dd HH:mm")
            };
            sb.AppendLine(string.Join(",", cols.Select(Escape)));
        }

        var encoding = new UTF8Encoding(true);
        var bytes = encoding.GetPreamble().Concat(encoding.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"drivers-{DateTime.Today:yyyy-MM-dd}.csv");
    }

    private static string Escape(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";

    private static bool Same(string? a, string? b) =>
        string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);

    private async Task LoadAsync()
    {
        var drivers = await _db.Drivers
            .Include(d => d.Cars).ThenInclude(c => c.Vehicle)
            .ToListAsync();

        var departures = await _db.Departures
            .Include(d => d.Vehicle)
            .OrderByDescending(d => d.DepartedAt)
            .ToListAsync();

        var rows = new List<Row>();

        foreach (var driver in drivers)
        {
            var list = departures
                .Where(d => Same(d.DriverName, driver.Name))
                .ToList();

            var phone = !string.IsNullOrWhiteSpace(driver.Phone)
                ? driver.Phone
                : list.Select(d => d.DriverPhone).FirstOrDefault(p => !string.IsNullOrWhiteSpace(p));

            var cars = driver.Cars.Select(c => c.Vehicle)
                .Concat(list.Select(d => d.Vehicle))
                .Where(v => v.Kind == VehicleKind.Car)
                .GroupBy(v => v.Id)
                .Select(g => g.First())
                .ToList();

            rows.Add(new Row(driver.Name, phone, list, cars));
        }

        foreach (var group in departures
            .Where(d => !string.IsNullOrWhiteSpace(d.DriverName))
            .GroupBy(d => d.DriverName.Trim()))
        {
            if (drivers.Any(d => Same(d.Name, group.Key))) continue;

            var list = group.ToList();
            var phone = list.Select(d => d.DriverPhone).FirstOrDefault(p => !string.IsNullOrWhiteSpace(p));
            var cars = list.Select(d => d.Vehicle)
                .Where(v => v.Kind == VehicleKind.Car)
                .GroupBy(v => v.Id)
                .Select(g => g.First())
                .ToList();

            rows.Add(new Row(group.Key, phone, list, cars));
        }

        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            rows = rows.Where(r =>
                    r.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    (r.Phone != null && r.Phone.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    r.Cars.Any(c =>
                        (c.Code != null && c.Code.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                        c.PlateNo.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        Rows = rows
            .OrderByDescending(r => r.Last?.DepartedAt)
            .ThenBy(r => r.Name)
            .ToList();
    }
}
