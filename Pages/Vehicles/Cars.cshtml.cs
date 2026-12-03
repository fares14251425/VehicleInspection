namespace VehicleInspection.Pages.Vehicles;

public class CarsModel : VehicleKindListModel
{
    public CarsModel(AppDb db) : base(db) { }

    protected override VehicleKind Kind => VehicleKind.Car;
    public override string KindTitle => "السيارات";
}
