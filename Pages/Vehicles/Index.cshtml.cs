using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public class IndexModel : PageModel
{
    private readonly AppDb _db;
    public IndexModel(AppDb db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? Kind { get; set; }
    public List<Vehicle> Items { get; set; } = new();

    public async Task OnGetAsync()
    {
        var q = _db.Vehicles.Include(v => v.Departures).AsQueryable();
        if (Kind.HasValue)
        {
            var k = (VehicleKind)Kind.Value;
            q = q.Where(v => v.Kind == k);
        }
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            q = q.Where(v => v.PlateNo.Contains(term));
        }
        Items = await q.OrderBy(v => v.Kind).ThenBy(v => v.PlateNo).ToListAsync();
    }
}
