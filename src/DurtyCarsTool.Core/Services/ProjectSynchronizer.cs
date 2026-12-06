using DurtyCarsTool.Core.Models;

namespace DurtyCarsTool.Core.Services;

public static class ProjectSynchronizer
{
    public static void AddScannedFiles(PackProject project, IEnumerable<PackFile> files)
    {
        var existingPaths = new HashSet<string>(
            project.AllFiles.Select(f => f.SourcePath),
            StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            if (!existingPaths.Add(file.SourcePath))
            {
                continue;
            }

            switch (file.Kind)
            {
                case PackFileKind.Meta:
                    project.MetaFiles.Add(file);
                    break;
                case PackFileKind.Audio:
                    project.ExtraFiles.Add(file);
                    break;
                default:
                    project.ExtraFiles.Add(file);
                    break;
            }
        }

        Regroup(project);
    }

    public static void Regroup(PackProject project)
    {
        var existingVehicles = project.Vehicles.ToList();
        var allStreamFiles = existingVehicles
            .SelectMany(v => v.Files)
            .Concat(project.ExtraFiles.Where(f => f.IsStream))
            .Where(f => f.IsStream)
            .GroupBy(f => f.SourcePath, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        var audioFiles = project.ExtraFiles.Where(f => f.IsAudio).ToList();
        var grouping = VehicleGrouper.Group(allStreamFiles);

        var existingByOriginal = new Dictionary<string, VehicleEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var vehicle in existingVehicles)
        {
            existingByOriginal.TryAdd(vehicle.OriginalSpawnCode, vehicle);
        }

        var vehicles = new List<VehicleEntry>();
        foreach (var group in grouping.Vehicles)
        {
            if (existingByOriginal.TryGetValue(group.SpawnCode, out var existing))
            {
                existing.Files = group.Files;
                vehicles.Add(existing);
                continue;
            }

            vehicles.Add(CreateVehicle(group.SpawnCode, group.Files));
        }

        var orphans = grouping.OrphanFiles.ToList();

        foreach (var orphan in orphans.ToList())
        {
            var lookupName = orphan.Kind == PackFileKind.Model && PackFile.IsHiModelName(orphan.BaseName)
                ? PackFile.SplitHiSuffix(orphan.BaseName).Root
                : orphan.BaseName;

            var match = vehicles
                .Where(v => VehicleGrouper.MatchesPrefix(lookupName, v.SpawnCode))
                .OrderByDescending(v => v.SpawnCode.Length)
                .FirstOrDefault();

            if (match is not null)
            {
                match.Files.Add(orphan);
                VehicleGrouper.SortFiles(match.Files);
                orphans.Remove(orphan);
            }
        }

        project.Vehicles = vehicles.OrderBy(v => v.SpawnCode, StringComparer.OrdinalIgnoreCase).ToList();
        project.ExtraFiles = orphans.Concat(audioFiles)
            .GroupBy(f => f.SourcePath, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();
    }

    public static void RemoveFile(PackProject project, PackFile file)
    {
        foreach (var vehicle in project.Vehicles)
        {
            vehicle.Files.RemoveAll(f => string.Equals(f.SourcePath, file.SourcePath, StringComparison.OrdinalIgnoreCase));
        }

        project.ExtraFiles.RemoveAll(f => string.Equals(f.SourcePath, file.SourcePath, StringComparison.OrdinalIgnoreCase));
        project.MetaFiles.RemoveAll(f => string.Equals(f.SourcePath, file.SourcePath, StringComparison.OrdinalIgnoreCase));
        Regroup(project);
    }

    public static void RemoveVehicle(PackProject project, VehicleEntry vehicle)
    {
        project.Vehicles.Remove(vehicle);
        Regroup(project);
    }

    public static VehicleEntry CreateVehicle(string spawnCode, List<PackFile> files)
    {
        var type = NameUtils.GuessVehicleType(spawnCode);
        return new VehicleEntry
        {
            SpawnCode = spawnCode,
            OriginalSpawnCode = spawnCode,
            DisplayName = NameUtils.Humanize(spawnCode),
            Make = "Durty",
            VehicleType = type,
            VehicleClass = NameUtils.GuessVehicleClass(spawnCode, type),
            AudioHash = NameUtils.DefaultAudioForType(type, spawnCode),
            Layout = NameUtils.DefaultLayoutForType(type, spawnCode),
            Files = files
        };
    }
}
