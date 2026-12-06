using System.Text.Json.Serialization;

namespace DurtyCarsTool.Core.Models;

public sealed class VehicleEntry
{
    public string SpawnCode { get; set; } = string.Empty;
    public string OriginalSpawnCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Make { get; set; } = "Durty";
    public string VehicleClass { get; set; } = "VC_SPORT";
    public string VehicleType { get; set; } = "VEHICLE_TYPE_CAR";
    public string Layout { get; set; } = "LAYOUT_STANDARD";
    public string AudioHash { get; set; } = "ADDER";
    public List<PackFile> Files { get; set; } = new();

    [JsonIgnore]
    public bool SpawnCodeChanged => !string.Equals(SpawnCode, OriginalSpawnCode, StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public PackFile? MainModel => Files.FirstOrDefault(f =>
        f.Kind == PackFileKind.Model
        && !PackFile.IsHiModelName(f.BaseName)
        && string.Equals(f.BaseName, OriginalSpawnCode, StringComparison.OrdinalIgnoreCase));

    [JsonIgnore]
    public PackFile? MainTexture => Files.FirstOrDefault(f =>
        f.Kind == PackFileKind.Texture
        && string.Equals(f.BaseName, OriginalSpawnCode, StringComparison.OrdinalIgnoreCase));

    [JsonIgnore]
    public bool HasMainModel => MainModel is not null;

    [JsonIgnore]
    public bool HasMainTexture => MainTexture is not null;

    [JsonIgnore]
    public int FileCount => Files.Count;
}
