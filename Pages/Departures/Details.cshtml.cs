using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Departures;

public class DetailsModel : PageModel
{
    private readonly AppDb _db;
    public DetailsModel(AppDb db) => _db = db;

    public Departure D { get; set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var d = await _db.Departures
            .Include(x => x.Vehicle)
            .Include(x => x.Trailer)
            .Include(x => x.Items).ThenInclude(i => i.ReceivableItem)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (d == null) return NotFound();
        D = d;
        return Page();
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
}
