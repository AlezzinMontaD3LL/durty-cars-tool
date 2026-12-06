using DurtyCarsTool.Core.Models;

namespace DurtyCarsTool.Core.Services;

public sealed class VehicleGroup
{
    public string SpawnCode { get; init; } = string.Empty;
    public string SourceDirectory { get; init; } = string.Empty;
    public List<PackFile> Files { get; } = new();
}

public sealed class GroupingResult
{
    public List<VehicleGroup> Vehicles { get; set; } = new();
    public List<PackFile> OrphanFiles { get; set; } = new();
}

public static class VehicleGrouper
{
    private static readonly char[] Separators = { '_', '+', '-' };

    public static GroupingResult Group(IEnumerable<PackFile> streamFiles)
    {
        var files = streamFiles.Where(f => f.IsStream)
            .OrderBy(f => f.FileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var groups = new List<VehicleGroup>();
        var assigned = new HashSet<PackFile>();
        var byCode = new Dictionary<string, VehicleGroup>(StringComparer.OrdinalIgnoreCase);

        // Every non-hi .yft is a vehicle candidate. Parts (bumper, spoiler, etc.)
        // are merged with their car in the next step.
        foreach (var file in files)
        {
            if (file.Kind != PackFileKind.Model || PackFile.IsHiModelName(file.BaseName)
                || IsLikelyVehiclePart(file.BaseName))
            {
                continue;
            }

            var code = file.BaseName.ToLowerInvariant();
            if (!byCode.TryGetValue(code, out var group))
            {
                group = new VehicleGroup
                {
                    SpawnCode = code,
                    SourceDirectory = Path.GetDirectoryName(file.SourcePath) ?? string.Empty
                };
                groups.Add(group);
                byCode[code] = group;
            }

            group.Files.Add(file);
            assigned.Add(file);
        }

        // A mod folder often contains extra .yft parts next to the main car.
        // If a folder has a single car with a main texture, treat the other
        // model files in that folder as parts of that car.
        var mergedGroups = new HashSet<VehicleGroup>();
        foreach (var folder in groups
                     .GroupBy(g => g.SourceDirectory, StringComparer.OrdinalIgnoreCase))
        {
            var folderGroups = folder.ToList();
            if (folderGroups.Count < 2)
            {
                continue;
            }

            var withMainTexture = folderGroups
                .Where(g => files.Any(f =>
                    f.Kind == PackFileKind.Texture
                    && string.Equals(Path.GetDirectoryName(f.SourcePath), g.SourceDirectory, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(f.BaseName, g.SpawnCode, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (withMainTexture.Count != 1)
            {
                continue;
            }

            var primary = withMainTexture[0];
            foreach (var part in folderGroups)
            {
                if (ReferenceEquals(part, primary))
                {
                    continue;
                }

                primary.Files.AddRange(part.Files);
                mergedGroups.Add(part);
            }
        }

        if (mergedGroups.Count > 0)
        {
            groups.RemoveAll(mergedGroups.Contains);
        }

        groups = groups.OrderBy(g => g.SpawnCode, StringComparer.OrdinalIgnoreCase).ToList();
        var orphans = new List<PackFile>();

        foreach (var file in files)
        {
            if (assigned.Contains(file))
            {
                continue;
            }

            var lookupName = file.Kind == PackFileKind.Model && PackFile.IsHiModelName(file.BaseName)
                ? PackFile.SplitHiSuffix(file.BaseName).Root
                : file.BaseName;

            var match = groups
                .Where(g => MatchesPrefix(lookupName, g.SpawnCode))
                .OrderByDescending(g => g.SpawnCode.Length)
                .FirstOrDefault();

            // Fallback: a file in the same folder as exactly one car belongs to it.
            if (match is null)
            {
                var directory = Path.GetDirectoryName(file.SourcePath) ?? string.Empty;
                var folderGroups = groups
                    .Where(g => string.Equals(g.SourceDirectory, directory, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (folderGroups.Count == 1)
                {
                    match = folderGroups[0];
                }
            }

            if (match is not null)
            {
                match.Files.Add(file);
            }
            else
            {
                orphans.Add(file);
            }
        }

        if (groups.Count == 1 && orphans.Count > 0)
        {
            groups[0].Files.AddRange(orphans);
            orphans.Clear();
        }

        foreach (var group in groups)
        {
            group.Files.Sort(CompareFiles);
        }

        return new GroupingResult
        {
            Vehicles = groups,
            OrphanFiles = orphans
        };
    }

    private static readonly string[] PartTokens =
    {
        "bumper", "skirt", "spoiler", "antenne", "antenna", "exhaust", "hood", "bonnet",
        "roof", "wing", "mirror", "diffuser", "rollcage", "roll_bar", "rollbar", "seat",
        "interior", "dashboard", "steering", "wheel", "rim", "caliper", "brake",
        "suspension", "chassis", "door", "trunk", "boot", "grille", "grill", "light",
        "headlight", "taillight", "plate", "badge", "decal", "livery", "snorkel",
        "bullbar", "tow_hook", "towhook", "canopy", "mudguard", "fender", "arch"
    };

    public static bool IsLikelyVehiclePart(string baseName)
    {
        var name = baseName.ToLowerInvariant();
        return PartTokens.Any(token =>
            name.Equals(token, StringComparison.Ordinal)
            || name.StartsWith(token + "_", StringComparison.Ordinal)
            || name.StartsWith(token + "-", StringComparison.Ordinal)
            || name.EndsWith("_" + token, StringComparison.Ordinal)
            || name.EndsWith("-" + token, StringComparison.Ordinal)
            || name.Contains("_" + token + "_", StringComparison.Ordinal)
            || name.Contains("-" + token + "-", StringComparison.Ordinal));
    }

    public static bool MatchesPrefix(string fileNameBase, string spawnCode)
    {
        if (string.IsNullOrEmpty(fileNameBase) || string.IsNullOrEmpty(spawnCode))
        {
            return false;
        }

        if (string.Equals(fileNameBase, spawnCode, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!fileNameBase.StartsWith(spawnCode, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return Separators.Contains(fileNameBase[spawnCode.Length]);
    }

    public static void SortFiles(List<PackFile> files)
    {
        files.Sort(CompareFiles);
    }

    public static int CompareFiles(PackFile a, PackFile b)
    {
        var rankA = Rank(a);
        var rankB = Rank(b);
        if (rankA != rankB)
        {
            return rankA.CompareTo(rankB);
        }

        return string.Compare(a.FileName, b.FileName, StringComparison.OrdinalIgnoreCase);
    }

    private static int Rank(PackFile file)
    {
        if (file.Kind == PackFileKind.Model && !PackFile.IsHiModelName(file.BaseName))
        {
            return 0;
        }

        if (file.Kind == PackFileKind.Model)
        {
            return 1;
        }

        if (file.Kind == PackFileKind.Texture)
        {
            return 2;
        }

        return 3;
    }
}
