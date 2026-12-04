using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection.Pages.Departures;

public class CreateModel : PageModel
{
    private readonly AppDb _db;
    public CreateModel(AppDb db) => _db = db;

    public class InputModel
    {
        [Required(ErrorMessage = "اختار المركبة")]
        public int? VehicleId { get; set; }

        public int? TrailerId { get; set; }

        [Required(ErrorMessage = "اكتب اسم السواق")]
        public string DriverName { get; set; } = "";

        [MaxLength(30, ErrorMessage = "رقم التليفون طويل أوي")]
        public string? DriverPhone { get; set; }

        public DateTime DepartedAt { get; set; } = DateTime.Now;
        public Condition Condition { get; set; } = Condition.Good;
        public string? ConditionNotes { get; set; }
        public int? Odometer { get; set; }
        public string? FuelLevel { get; set; }
        public string? OtherItems { get; set; }

        [Required(ErrorMessage = "اكتب اسم الفاحص")]
        public string InspectorName { get; set; } = "";

        public List<int> ItemIds { get; set; } = new();
    }

    [BindProperty] public InputModel Input { get; set; } = new();
    public List<Vehicle> Vehicles { get; set; } = new();
    public List<ReceivableItem> Items { get; set; } = new();

    public async Task OnGetAsync(int? vehicleId)
    {
        if (vehicleId.HasValue) Input.VehicleId = vehicleId.Value;
        await LoadAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync();
            return Page();
        }

        var vehicleKind = await _db.Vehicles
            .Where(v => v.Id == Input.VehicleId)
            .Select(v => (VehicleKind?)v.Kind)
            .FirstOrDefaultAsync();
        if (vehicleKind == null)
        {
            ModelState.AddModelError("Input.VehicleId", "المركبة غير موجودة");
            await LoadAsync();
            return Page();
        }

        // المقطورة بتتسجل للسيارات بس
        Input.TrailerId = vehicleKind == VehicleKind.Car ? Input.TrailerId : null;
        if (Input.TrailerId is int trailerId &&
            !await _db.Vehicles.AnyAsync(v => v.Id == trailerId && v.Kind == VehicleKind.Trailer))
        {
            ModelState.AddModelError("Input.TrailerId", "اختار مقطورة صحيحة");
            await LoadAsync();
            return Page();
        }

        var d = new Departure
        {
            VehicleId = Input.VehicleId!.Value,
            TrailerId = Input.TrailerId,
            DriverName = Input.DriverName.Trim(),
            DriverPhone = Clean(Input.DriverPhone),
            DepartedAt = Input.DepartedAt,
            Condition = Input.Condition,
            ConditionNotes = Input.ConditionNotes,
            Odometer = Input.Odometer,
            FuelLevel = Input.FuelLevel,
            OtherItems = Input.OtherItems,
            InspectorName = Input.InspectorName.Trim()
        };
        foreach (var id in Input.ItemIds.Distinct())
            d.Items.Add(new DepartureItem { ReceivableItemId = id });

        _db.Departures.Add(d);
        await _db.SaveChangesAsync();
        return RedirectToPage("Details", new { id = d.Id });
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task LoadAsync()
    {
        Vehicles = await _db.Vehicles.OrderBy(v => v.Kind).ThenBy(v => v.PlateNo).ToListAsync();
        Items = await _db.ReceivableItems.OrderBy(i => i.Id).ToListAsync();
    }
}
