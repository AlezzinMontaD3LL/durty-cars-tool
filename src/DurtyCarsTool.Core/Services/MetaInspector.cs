using System.Xml.Linq;
using DurtyCarsTool.Core.Models;

namespace DurtyCarsTool.Core.Services;

public sealed class MetaInspection
{
    public List<string> VehicleModelNames { get; } = new();
    public List<string> VariationModelNames { get; } = new();
    public List<string> HandlingNames { get; } = new();
    public List<string> KitNames { get; } = new();
    public List<string> Errors { get; } = new();

    public bool HasMeta(MetaKind kind) => kind switch
    {
        MetaKind.Vehicles => VehicleModelNames.Count > 0,
        MetaKind.CarVariations => VariationModelNames.Count > 0,
        MetaKind.Handling => HandlingNames.Count > 0,
        MetaKind.CarCols => KitNames.Count > 0,
        _ => false
    };
}

public static class MetaInspector
{
    public static MetaInspection Inspect(IEnumerable<PackFile> metaFiles)
    {
        var result = new MetaInspection();

        foreach (var file in metaFiles)
        {
            var kind = MetaCatalog.Classify(file.FileName);
            if (kind == MetaKind.Other)
            {
                continue;
            }

            try
            {
                var document = XDocument.Load(file.SourcePath, LoadOptions.None);
                switch (kind)
                {
                    case MetaKind.Vehicles:
                        AddValues(document, "modelName", result.VehicleModelNames);
                        break;
                    case MetaKind.CarVariations:
                        AddValues(document, "modelName", result.VariationModelNames);
                        break;
                    case MetaKind.Handling:
                        AddValues(document, "handlingName", result.HandlingNames);
                        break;
                    case MetaKind.CarCols:
                        AddValues(document, "kitName", result.KitNames);
                        break;
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"No se pudo leer {file.FileName}: {ex.Message}");
            }
        }

        Deduplicate(result.VehicleModelNames);
        Deduplicate(result.VariationModelNames);
        Deduplicate(result.HandlingNames);
        Deduplicate(result.KitNames);
        return result;
    }

    public static string ResolveHandlingId(VehicleEntry vehicle, MetaInspection inspection)
    {
        if (inspection.HandlingNames.Count == 0)
        {
            return vehicle.SpawnCode.ToUpperInvariant();
        }

        var exact = inspection.HandlingNames.FirstOrDefault(h =>
            string.Equals(h, vehicle.SpawnCode, StringComparison.OrdinalIgnoreCase)
            || string.Equals(h, vehicle.OriginalSpawnCode, StringComparison.OrdinalIgnoreCase));

        if (exact is not null)
        {
            return exact;
        }

        if (inspection.HandlingNames.Count == 1)
        {
            return inspection.HandlingNames[0];
        }

        return vehicle.SpawnCode.ToUpperInvariant();
    }

    public static IReadOnlyList<string> ResolveKits(VehicleEntry vehicle, MetaInspection inspection, int vehicleCount)
    {
        if (inspection.KitNames.Count == 0)
        {
            return Array.Empty<string>();
        }

        var matching = inspection.KitNames
            .Where(k => k.Contains(vehicle.OriginalSpawnCode, StringComparison.OrdinalIgnoreCase)
                || k.Contains(vehicle.SpawnCode, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matching.Count > 0)
        {
            return matching;
        }

        return vehicleCount == 1 ? inspection.KitNames : Array.Empty<string>();
    }

    private static void AddValues(XDocument document, string elementName, List<string> target)
    {
        foreach (var element in document.Descendants(elementName))
        {
            var value = element.Value.Trim();
            if (!string.IsNullOrWhiteSpace(value))
            {
                target.Add(value);
            }
        }
    }

    private static void Deduplicate(List<string> values)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = values.Count - 1; i >= 0; i--)
        {
            if (!seen.Add(values[i]))
            {
                values.RemoveAt(i);
            }
        }
    }
}
