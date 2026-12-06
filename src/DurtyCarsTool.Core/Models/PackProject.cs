using System.Text.Json.Serialization;

namespace DurtyCarsTool.Core.Models;

public sealed class PackProject
{
    public string ResourceName { get; set; } = "mi_pack_vehiculos";
    public string Author { get; set; } = "Tu Nombre";
    public string Description { get; set; } = "Recurso vehicular generado con Durty Cars Tool";
    public List<VehicleEntry> Vehicles { get; set; } = new();
    public List<PackFile> ExtraFiles { get; set; } = new();
    public List<PackFile> MetaFiles { get; set; } = new();

    [JsonIgnore]
    public IEnumerable<PackFile> AllFiles =>
        Vehicles.SelectMany(v => v.Files).Concat(ExtraFiles).Concat(MetaFiles);

    [JsonIgnore]
    public IEnumerable<PackFile> StreamFiles =>
        Vehicles.SelectMany(v => v.Files).Concat(ExtraFiles).Where(f => f.IsStream);

    [JsonIgnore]
    public IEnumerable<PackFile> AudioFiles => ExtraFiles.Where(f => f.IsAudio);

    [JsonIgnore]
    public int TotalFileCount => AllFiles.Count();
}
