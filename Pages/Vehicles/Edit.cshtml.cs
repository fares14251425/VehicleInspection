using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Vehicles;

public class EditModel : PageModel
{
    private readonly AppDb _db;
    public EditModel(AppDb db) => _db = db;

    [BindProperty] public Vehicle Vehicle { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int? id, int? kind)
    {
        if (id.HasValue)
        {
            var v = await _db.Vehicles.FindAsync(id.Value);
            if (v == null) return NotFound();
            Vehicle = v;
        }
        else if (kind.HasValue)
        {
            Vehicle.Kind = (VehicleKind)kind.Value;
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
            if (Vehicle.Kind == VehicleKind.Trailer)
            {
                Vehicle.AxleCount ??= 2;
                Vehicle.SpareCount ??= 1;
            }
            _db.Vehicles.Add(Vehicle);
        }
        else
        {
            var existing = await _db.Vehicles.FindAsync(Vehicle.Id);
            if (existing == null) return NotFound();
            existing.Kind = Vehicle.Kind;
            existing.PlateNo = Vehicle.PlateNo;
            existing.Code = string.IsNullOrWhiteSpace(Vehicle.Code) ? null : Vehicle.Code.Trim();
            existing.Model = string.IsNullOrWhiteSpace(Vehicle.Model) ? null : Vehicle.Model.Trim();
            existing.Brand = string.IsNullOrWhiteSpace(Vehicle.Brand) ? null : Vehicle.Brand.Trim();
            existing.Color = string.IsNullOrWhiteSpace(Vehicle.Color) ? null : Vehicle.Color.Trim();
            existing.AxleCount = Vehicle.AxleCount;
            existing.SpareCount = Vehicle.SpareCount;
            existing.Notes = Vehicle.Notes;
        }
        await _db.SaveChangesAsync();
        return RedirectToPage(Vehicle.Kind == VehicleKind.Car ? "Cars" : "Trailers");
    }
}
