using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public class EditModel : PageModel
{
    private readonly AppDb _db;
    public EditModel(AppDb db) => _db = db;

    [BindProperty] public Vehicle Vehicle { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id.HasValue)
        {
            var v = await _db.Vehicles.FindAsync(id.Value);
            if (v == null) return NotFound();
            Vehicle = v;
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        Vehicle.PlateNo = Vehicle.PlateNo.Trim();
        var dup = await _db.Vehicles.AnyAsync(x => x.Kind == Vehicle.Kind && x.PlateNo == Vehicle.PlateNo && x.Id != Vehicle.Id);
        if (dup)
        {
            ModelState.AddModelError("Vehicle.PlateNo", "الرقم ده موجود قبل كده");
            return Page();
        }

        if (Vehicle.Id == 0)
        {
            _db.Vehicles.Add(Vehicle);
        }
        else
        {
            var existing = await _db.Vehicles.FindAsync(Vehicle.Id);
            if (existing == null) return NotFound();
            existing.Kind = Vehicle.Kind;
            existing.PlateNo = Vehicle.PlateNo;
            existing.Notes = Vehicle.Notes;
        }
        await _db.SaveChangesAsync();
        return RedirectToPage("Index");
    }
}
