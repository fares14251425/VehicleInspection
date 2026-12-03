using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Print;

public class InspectionModel : PageModel
{
    private readonly AppDb _db;
    public InspectionModel(AppDb db) => _db = db;

    public List<Vehicle> Cars { get; set; } = new();
    public List<Vehicle> Trailers { get; set; } = new();

    public Vehicle? Car { get; set; }
    public Vehicle? Trailer { get; set; }

    public Dictionary<string, VehicleTire> CarTires { get; set; } = new();
    public Dictionary<string, VehicleTire> TrailerTires { get; set; } = new();

    public DateTime SheetDate { get; set; } = DateTime.Today;
    public string DriverName { get; set; } = "";
    public string InspectorName { get; set; } = "";

    public bool ShowSheet => Car != null && Trailer != null;
    public List<TireLayout.Pos> CarLayout { get; set; } = new();
    public List<TireLayout.Pos> TrailerLayout { get; set; } = new();

    public async Task OnGetAsync(int? carId, int? trailerId, DateTime? date, string? driver, string? inspector)
    {
        Cars = await _db.Vehicles.AsNoTracking()
            .Where(v => v.Kind == VehicleKind.Car)
            .ToListAsync();
        Trailers = await _db.Vehicles.AsNoTracking()
            .Where(v => v.Kind == VehicleKind.Trailer)
            .ToListAsync();

        Cars = Cars.OrderBy(v => CodeNumber(v.Code)).ThenBy(v => v.PlateNo).ToList();
        Trailers = Trailers.OrderBy(v => CodeNumber(v.Code)).ThenBy(v => v.PlateNo).ToList();

        SheetDate = (date ?? DateTime.Today).Date;
        DriverName = driver?.Trim() ?? "";
        InspectorName = inspector?.Trim() ?? "";

        if (carId.HasValue)
        {
            Car = await _db.Vehicles.AsNoTracking()
                .Include(v => v.Tires)
                .FirstOrDefaultAsync(v => v.Id == carId.Value && v.Kind == VehicleKind.Car);
        }

        if (trailerId.HasValue)
        {
            Trailer = await _db.Vehicles.AsNoTracking()
                .Include(v => v.Tires)
                .FirstOrDefaultAsync(v => v.Id == trailerId.Value && v.Kind == VehicleKind.Trailer);
        }

        if (Car != null)
        {
            CarLayout = TireLayout.For(Car);
            CarTires = Car.Tires
                .Where(t => !string.IsNullOrWhiteSpace(t.SerialNo))
                .GroupBy(t => t.Position)
                .ToDictionary(g => g.Key, g => g.First());
        }

        if (Trailer != null)
        {
            TrailerLayout = TireLayout.For(Trailer);
            TrailerTires = Trailer.Tires
                .Where(t => !string.IsNullOrWhiteSpace(t.SerialNo))
                .GroupBy(t => t.Position)
                .ToDictionary(g => g.Key, g => g.First());
        }
    }

    private static int CodeNumber(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return int.MaxValue;
        var digits = new string(code.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n)
            ? n
            : int.MaxValue;
    }

    public string TireSerial(Dictionary<string, VehicleTire> tires, string position) =>
        tires.TryGetValue(position, out var t) && !string.IsNullOrWhiteSpace(t.SerialNo)
            ? t.SerialNo!
            : "";
}
