using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Departures;

public class IndexModel : PageModel
{
    private readonly AppDb _db;
    public IndexModel(AppDb db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public List<Departure> Items { get; set; } = new();

    public async Task OnGetAsync()
    {
        var q = _db.Departures.Include(d => d.Vehicle).Include(d => d.Trailer).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            q = q.Where(d => d.Vehicle.PlateNo.Contains(term) || d.DriverName.Contains(term));
        }
        Items = await q.OrderByDescending(d => d.DepartedAt).ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var d = await _db.Departures
            .Include(x => x.Items)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (d != null)
        {
            _db.DepartureItems.RemoveRange(d.Items);
            _db.Departures.Remove(d);
            await _db.SaveChangesAsync();
            TempData["Message"] = "تم حذف عملية التسليم بنجاح.";
        }

        return RedirectToPage("Index");
    }

    public async Task<IActionResult> OnGetExportAsync()
    {
        var rows = await _db.Departures
            .Include(d => d.Vehicle)
            .Include(d => d.Items).ThenInclude(i => i.ReceivableItem)
            .OrderByDescending(d => d.DepartedAt)
            .ToListAsync();

        var sb = new StringBuilder();
        sb.AppendLine("النوع,الرقم,السواق,تليفون السواق,التاريخ,الحالة,تفاصيل الحالة,العداد,الوقود,المستلمات,مستلمات أخرى,الفاحص");
        foreach (var d in rows)
        {
            var cols = new[]
            {
                Labels.Kind(d.Vehicle.Kind), d.Vehicle.PlateNo, d.DriverName, d.DriverPhone,
                d.DepartedAt.ToString("yyyy-MM-dd HH:mm"), Labels.Cond(d.Condition), d.ConditionNotes,
                d.Odometer?.ToString(), d.FuelLevel,
                string.Join(" - ", d.Items.Select(i => i.ReceivableItem.Name)), d.OtherItems, d.InspectorName
            };
            sb.AppendLine(string.Join(",", cols.Select(Csv)));
        }

        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "departures.csv");
    }

    private static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
}
