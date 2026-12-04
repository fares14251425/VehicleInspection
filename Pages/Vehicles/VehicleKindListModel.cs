using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public abstract class VehicleKindListModel : PageModel
{
    private readonly AppDb _db;
    protected VehicleKindListModel(AppDb db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public List<Vehicle> Items { get; set; } = new();

    protected abstract VehicleKind Kind { get; }
    public abstract string KindTitle { get; }
    public int KindValue => (int)Kind;

    public async Task OnGetAsync()
    {
        var q = _db.Vehicles
            .Include(v => v.Departures)
            .Include(v => v.OdometerReadings)
            .Where(v => v.Kind == Kind);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var term = Q.Trim();
            q = q.Where(v => v.PlateNo.Contains(term) || (v.Code != null && v.Code.Contains(term)));
        }
        Items = await q.OrderBy(v => v.PlateNo).ToListAsync();
    }
}
