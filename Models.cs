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

    /// <summary>كود المركبة في ملفات الشركة، مثال: TR14 للسيارة و CH15 للمقطورة.</summary>
    [MaxLength(20)]
    public string? Code { get; set; }

    [MaxLength(30)] public string? Model { get; set; }
    [MaxLength(60)] public string? Brand { get; set; }
    [MaxLength(30)] public string? Color { get; set; }
    [MaxLength(30)] public string? Engine { get; set; }

    /// <summary>عدد المحاور للمقطورة (2 أو 3).</summary>
    public int? AxleCount { get; set; }

    /// <summary>عدد الإطارات الاحتياطية للمقطورة.</summary>
    public int? SpareCount { get; set; }

    public string? Notes { get; set; }

    [ValidateNever]
    public List<Departure> Departures { get; set; } = new();

    [ValidateNever]
    public List<VehicleTire> Tires { get; set; } = new();

    [ValidateNever]
    public List<OdometerReading> OdometerReadings { get; set; } = new();
}

/// <summary>إطار مركبة بسريل رقمه وموقعه على السيارة أو المقطورة.</summary>
public class VehicleTire
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    [MaxLength(20)] public string Position { get; set; } = "";
    [MaxLength(60)] public string PositionLabel { get; set; } = "";
    [MaxLength(10)] public string? Axle { get; set; }

    [MaxLength(60)] public string? SerialNo { get; set; }
    [MaxLength(60)] public string? Brand { get; set; }
    [MaxLength(20)] public string? Size { get; set; }
    public int SortOrder { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>قراءة عدّاد مسجلة لتاريخ معين.</summary>
public class OdometerReading
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    public DateTime ReadingDate { get; set; }
    public long Value { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class Departure
{
    public int Id { get; set; }
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;

    public int? TrailerId { get; set; }
    [ValidateNever]
    public Vehicle? Trailer { get; set; }

    public string DriverName { get; set; } = "";

    /// <summary>رقم تليفون السواق، بيتسجل مع كل تسليم وبيظهر في شاشة السواقين.</summary>
    [MaxLength(30)]
    public string? DriverPhone { get; set; }

    public DateTime DepartedAt { get; set; }
    public Condition Condition { get; set; }
    public string? ConditionNotes { get; set; }
    public int? Odometer { get; set; }
    public string? FuelLevel { get; set; }
    public string? OtherItems { get; set; }
    public string InspectorName { get; set; } = "";
    public List<DepartureItem> Items { get; set; } = new();
}

/// <summary>سواق وأرقام تليفونه، مستقل عن سجلات التسليم وبيربطه بالعربيات اللي بيسوقها.</summary>
public class Driver
{
    public int Id { get; set; }

    [Required(ErrorMessage = "اكتب اسم السواق"), MaxLength(120)]
    public string Name { get; set; } = "";

    /// <summary>رقم أو رقمين تليفون مفصولين بـ « - ».</summary>
    [MaxLength(60)]
    public string? Phone { get; set; }

    [ValidateNever]
    public List<DriverVehicle> Cars { get; set; } = new();
}

/// <summary>ربط السواق بالعربيات اللي بيسوقها.</summary>
public class DriverVehicle
{
    public int Id { get; set; }
    public int DriverId { get; set; }

    [ValidateNever]
    public Driver Driver { get; set; } = null!;

    public int VehicleId { get; set; }

    [ValidateNever]
    public Vehicle Vehicle { get; set; } = null!;
}

/// <summary>ربط العربية بالمقطورة اللي بتتحرك معاها.</summary>
public class VehiclePair
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public Vehicle Car { get; set; } = null!;
    public int TrailerId { get; set; }
    public Vehicle Trailer { get; set; } = null!;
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

    public static string CondClass(Condition c) => c switch
    {
        Condition.Excellent => "ok",
        Condition.Good => "good",
        Condition.NeedsMaintenance => "warn",
        _ => "danger"
    };

    public static string Day(DayOfWeek day) => day switch
    {
        DayOfWeek.Saturday => "السبت",
        DayOfWeek.Sunday => "الأحد",
        DayOfWeek.Monday => "الاتنين",
        DayOfWeek.Tuesday => "الثلاثاء",
        DayOfWeek.Wednesday => "الأربعاء",
        DayOfWeek.Thursday => "الخميس",
        _ => "الجمعة"
    };
}

/// <summary>توزيع الإطارات القياسي لكل نوع مركبة، مستخدم في شاشة التعديل والطباعة.</summary>
public static class TireLayout
{
    public record Pos(string Code, string Label, string? Axle, int Order);

    public static List<Pos> ForCar() => new()
    {
        new("SL",  "لاسيه شمال (SL)",              null, 1),
        new("SR",  "لاسيه يمين (SR)",               null, 2),
        new("RL1", "دفرنس شمال 1 (RL I)",           null, 3),
        new("RL2", "دفرنس شمال 2 (RL II)",          null, 4),
        new("RR1", "دفرنس يمين 1 (RR I)",           null, 5),
        new("RR2", "دفرنس يمين 2 (RR II)",          null, 6),
    };

    public static List<Pos> ForTrailer(int axleCount, int spareCount)
    {
        if (axleCount < 2 || axleCount > 3) axleCount = 2;
        if (spareCount < 1 || spareCount > 2) spareCount = 1;

        var list = new List<Pos>();
        var order = 1;
        for (var axle = 1; axle <= axleCount; axle++)
        {
            var a = $"AX{axle}";
            list.Add(new Pos($"{a}-LI",  $"محور {axle} - شمال خارجي ({a}-LI)",  a, order++));
            list.Add(new Pos($"{a}-LII", $"محور {axle} - شمال داخلي ({a}-LII)", a, order++));
            list.Add(new Pos($"{a}-RI",  $"محور {axle} - يمين خارجي ({a}-RI)",  a, order++));
            list.Add(new Pos($"{a}-RII", $"محور {axle} - يمين داخلي ({a}-RII)", a, order++));
        }
        for (var s = 1; s <= spareCount; s++)
            list.Add(new Pos($"SPARE{s}", spareCount == 1 ? "استبن" : $"استبن {s}", null, order++));

        return list;
    }

    public static List<Pos> For(Vehicle v) => v.Kind == VehicleKind.Car
        ? ForCar()
        : ForTrailer(v.AxleCount ?? 2, v.SpareCount ?? 1);
}

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<Departure> Departures => Set<Departure>();
    public DbSet<ReceivableItem> ReceivableItems => Set<ReceivableItem>();
    public DbSet<DepartureItem> DepartureItems => Set<DepartureItem>();
    public DbSet<VehicleTire> VehicleTires => Set<VehicleTire>();
    public DbSet<OdometerReading> OdometerReadings => Set<OdometerReading>();
    public DbSet<VehiclePair> VehiclePairs => Set<VehiclePair>();
    public DbSet<Driver> Drivers => Set<Driver>();
    public DbSet<DriverVehicle> DriverVehicles => Set<DriverVehicle>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<DepartureItem>().HasKey(x => new { x.DepartureId, x.ReceivableItemId });
        b.Entity<Vehicle>().HasIndex(v => new { v.Kind, v.PlateNo }).IsUnique();
        b.Entity<Vehicle>().HasIndex(v => v.Code);
        b.Entity<VehicleTire>().HasIndex(t => new { t.VehicleId, t.Position }).IsUnique();
        b.Entity<VehicleTire>()
            .HasOne(t => t.Vehicle)
            .WithMany(v => v.Tires)
            .HasForeignKey(t => t.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<OdometerReading>()
            .HasOne(r => r.Vehicle)
            .WithMany(v => v.OdometerReadings)
            .HasForeignKey(r => r.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<OdometerReading>().HasIndex(r => new { r.VehicleId, r.ReadingDate });
        b.Entity<Driver>().HasIndex(d => d.Name).IsUnique();
        b.Entity<DriverVehicle>().HasIndex(x => new { x.DriverId, x.VehicleId }).IsUnique();
        b.Entity<DriverVehicle>()
            .HasOne(x => x.Driver)
            .WithMany(d => d.Cars)
            .HasForeignKey(x => x.DriverId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<DriverVehicle>()
            .HasOne(x => x.Vehicle)
            .WithMany()
            .HasForeignKey(x => x.VehicleId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<VehiclePair>().HasIndex(p => p.CarId).IsUnique();
        b.Entity<VehiclePair>().HasIndex(p => p.TrailerId);
        b.Entity<VehiclePair>()
            .HasOne(p => p.Car)
            .WithMany()
            .HasForeignKey(p => p.CarId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<VehiclePair>()
            .HasOne(p => p.Trailer)
            .WithMany()
            .HasForeignKey(p => p.TrailerId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<Departure>()
            .HasOne(d => d.Trailer)
            .WithMany()
            .HasForeignKey(d => d.TrailerId)
            .OnDelete(DeleteBehavior.SetNull);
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
