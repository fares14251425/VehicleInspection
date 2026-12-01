using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;

namespace VehicleInspection;

public enum VehicleKind { Car = 1, Trailer = 2 }
public enum Condition { Excellent = 1, Good = 2, NeedsMaintenance = 3, Damaged = 4 }

public class Vehicle
{
    public int Id { get; set; }
    public VehicleKind Kind { get; set; }

    [Required(ErrorMessage = "اكتب رقم اللوحة"), MaxLength(50)]
    public string PlateNo { get; set; } = "";

    public string? Notes { get; set; }

    [ValidateNever]
    public List<Departure> Departures { get; set; } = new();
}

public class Departure
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;
    public string DriverName { get; set; } = "";
    public DateTime DepartedAt { get; set; }
    public Condition Condition { get; set; }
    public string? ConditionNotes { get; set; }
    public int? Odometer { get; set; }
    public string? FuelLevel { get; set; }
    public string? OtherItems { get; set; }
    public string InspectorName { get; set; } = "";
    public List<DepartureItem> Items { get; set; } = new();
}

public class ReceivableItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class DepartureItem
{
    public int DepartureId { get; set; }
    public Departure Departure { get; set; } = null!;
    public int ReceivableItemId { get; set; }
    public ReceivableItem ReceivableItem { get; set; } = null!;
}

public static class Labels
{
    public static string Kind(VehicleKind k) => k == VehicleKind.Car ? "سيارة" : "مقطورة";

    public static string Cond(Condition c) => c switch
    {
        Condition.Excellent => "ممتازة",
        Condition.Good => "جيدة",
        Condition.NeedsMaintenance => "تحتاج صيانة",
        _ => "متضررة"
    };
}

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Departure> Departures => Set<Departure>();
    public DbSet<ReceivableItem> ReceivableItems => Set<ReceivableItem>();
    public DbSet<DepartureItem> DepartureItems => Set<DepartureItem>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<DepartureItem>().HasKey(x => new { x.DepartureId, x.ReceivableItemId });
        b.Entity<Vehicle>().HasIndex(v => new { v.Kind, v.PlateNo }).IsUnique();
    }
}

public static class Seed
{
    public static void Run(AppDb db)
    {
        if (!db.Vehicles.Any())
        {
            for (int i = 1; i <= 114; i++)
                db.Vehicles.Add(new Vehicle { Kind = VehicleKind.Car, PlateNo = $"سيارة-{i:000}" });
            for (int i = 1; i <= 120; i++)
                db.Vehicles.Add(new Vehicle { Kind = VehicleKind.Trailer, PlateNo = $"مقطورة-{i:000}" });
        }
        if (!db.ReceivableItems.Any())
        {
            var names = new[]
            {
                "مفتاح السيارة", "رخصة السيارة", "الاستبن (العجلة الاحتياطي)", "العدة (الرافعة والمفتاح)",
                "طفاية حريق", "مثلث تحذير", "شنطة إسعافات", "جهاز تتبع / GPS", "كروت وقود", "أوراق الشحنة"
            };
            foreach (var n in names) db.ReceivableItems.Add(new ReceivableItem { Name = n });
        }
        db.SaveChanges();
    }
}
