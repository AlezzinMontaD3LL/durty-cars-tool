namespace DurtyCarsTool.Core.Services;

public enum MetaKind
{
    Vehicles,
    CarVariations,
    CarCols,
    Handling,
    VehicleLayouts,
    ContentUnlocks,
    ShopVehicle,
    Other
}

public static class MetaCatalog
{
    public static MetaKind Classify(string fileName)
    {
        return Path.GetFileName(fileName).ToLowerInvariant() switch
        {
            "vehicles.meta" => MetaKind.Vehicles,
            "carvariations.meta" => MetaKind.CarVariations,
            "carcols.meta" => MetaKind.CarCols,
            "handling.meta" => MetaKind.Handling,
            "vehiclelayouts.meta" or "vehiclelayout.meta" => MetaKind.VehicleLayouts,
            "contentunlocks.meta" or "carcontentunlocks.meta" => MetaKind.ContentUnlocks,
            "shop_vehicle.meta" or "shopvehicle.meta" => MetaKind.ShopVehicle,
            _ => MetaKind.Other
        };
    }

    public static string? DataFileType(MetaKind kind) => kind switch
    {
        MetaKind.Vehicles => "VEHICLE_METADATA_FILE",
        MetaKind.CarVariations => "VEHICLE_VARIATION_FILE",
        MetaKind.CarCols => "CARCOLS_FILE",
        MetaKind.Handling => "HANDLING_FILE",
        MetaKind.VehicleLayouts => "VEHICLE_LAYOUTS_FILE",
        MetaKind.ContentUnlocks => "CONTENT_UNLOCKING_META_FILE",
        MetaKind.ShopVehicle => "VEHICLE_SHOP_DLC_FILE",
        _ => null
    };

    public static int LoadOrder(MetaKind kind) => kind switch
    {
        MetaKind.Handling => 10,
        MetaKind.CarCols => 20,
        MetaKind.CarVariations => 30,
        MetaKind.VehicleLayouts => 40,
        MetaKind.ContentUnlocks => 50,
        MetaKind.ShopVehicle => 60,
        MetaKind.Vehicles => 90,
        _ => 70
    };
}
