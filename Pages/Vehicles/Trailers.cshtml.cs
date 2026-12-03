namespace VehicleInspection.Pages.Vehicles;

public class TrailersModel : VehicleKindListModel
{
    public TrailersModel(AppDb db) : base(db) { }

    protected override VehicleKind Kind => VehicleKind.Trailer;
    public override string KindTitle => "المقطورات";
}
