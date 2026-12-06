using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using DurtyCarsTool.Core.Models;

namespace DurtyCarsTool.Core.Services;

public sealed class ResourceBuilder
{
    public ValidationResult Validate(PackProject project, BuildOptions options)
    {
        var result = new ValidationResult();

        if (!NameUtils.IsValidResourceName(project.ResourceName))
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                "El nombre del recurso no es válido. Usa letras, números, guiones y guiones bajos (sin espacios)."));
        }

        if (project.Vehicles.Count == 0)
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                "No hay vehículos. Agrega al menos un archivo .yft principal."));
        }

        if (string.IsNullOrWhiteSpace(options.OutputDirectory))
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Error, "Selecciona una carpeta de salida."));
        }

        var duplicateCodes = project.Vehicles
            .GroupBy(v => v.SpawnCode, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();

        foreach (var code in duplicateCodes)
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                $"El código spawn '{code}' está repetido. Cada vehículo debe tener un código único."));
        }

        foreach (var vehicle in project.Vehicles)
        {
            if (!NameUtils.IsValidSpawnCode(vehicle.SpawnCode))
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                    $"El código spawn '{vehicle.SpawnCode}' no es válido. Usa minúsculas, números y guiones bajos.",
                    vehicle.SpawnCode));
            }

            if (!vehicle.HasMainModel)
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                    $"No se encontró el modelo principal de '{vehicle.SpawnCode}' (archivo {vehicle.OriginalSpawnCode}.yft).",
                    vehicle.SpawnCode));
            }

            if (!vehicle.HasMainTexture)
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                    $"El vehículo '{vehicle.SpawnCode}' no tiene textura principal ({vehicle.OriginalSpawnCode}.ytd).",
                    vehicle.SpawnCode));
            }

            if (string.IsNullOrWhiteSpace(vehicle.DisplayName))
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                    $"El vehículo '{vehicle.SpawnCode}' no tiene nombre visible.", vehicle.SpawnCode));
            }

            foreach (var file in vehicle.Files)
            {
                if (!File.Exists(file.SourcePath))
                {
                    result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                        $"Falta el archivo '{file.FileName}' en el disco.", vehicle.SpawnCode));
                }
            }
        }

        foreach (var file in project.ExtraFiles.Concat(project.MetaFiles))
        {
            if (!File.Exists(file.SourcePath))
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                    $"Falta el archivo '{file.FileName}' en el disco."));
            }
        }

        var inspection = MetaInspector.Inspect(project.MetaFiles);
        foreach (var error in inspection.Errors)
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Warning, error));
        }

        var hasVehiclesMeta = project.MetaFiles.Any(f => MetaCatalog.Classify(f.FileName) == MetaKind.Vehicles);
        var hasVariationsMeta = project.MetaFiles.Any(f => MetaCatalog.Classify(f.FileName) == MetaKind.CarVariations);
        var hasHandlingMeta = project.MetaFiles.Any(f => MetaCatalog.Classify(f.FileName) == MetaKind.Handling);

        if (hasVehiclesMeta)
        {
            foreach (var vehicle in project.Vehicles.Where(v => v.SpawnCodeChanged))
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                    $"Cambiaste el spawn de '{vehicle.OriginalSpawnCode}' a '{vehicle.SpawnCode}' pero usas un vehicles.meta propio. Devuelve el nombre original o quita el meta.",
                    vehicle.SpawnCode));
            }

            foreach (var vehicle in project.Vehicles)
            {
                if (!inspection.VehicleModelNames.Contains(vehicle.SpawnCode, StringComparer.OrdinalIgnoreCase))
                {
                    result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                        $"Tu vehicles.meta no contiene el modelo '{vehicle.SpawnCode}'. Revisa el meta antes de instalar.",
                        vehicle.SpawnCode));
                }
            }
        }

        if (hasVariationsMeta)
        {
            foreach (var vehicle in project.Vehicles.Where(v => v.SpawnCodeChanged))
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                    $"Cambiaste el spawn de '{vehicle.OriginalSpawnCode}' a '{vehicle.SpawnCode}' pero usas un carvariations.meta propio. Devuelve el nombre original o quita el meta.",
                    vehicle.SpawnCode));
            }

            foreach (var vehicle in project.Vehicles)
            {
                if (!inspection.VariationModelNames.Contains(vehicle.SpawnCode, StringComparer.OrdinalIgnoreCase))
                {
                    result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                        $"Tu carvariations.meta no contiene el modelo '{vehicle.SpawnCode}'.",
                        vehicle.SpawnCode));
                }
            }
        }

        if (hasHandlingMeta && inspection.HandlingNames.Count > 1)
        {
            foreach (var vehicle in project.Vehicles)
            {
                var hasMatch = inspection.HandlingNames.Any(h =>
                    string.Equals(h, vehicle.SpawnCode, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(h, vehicle.OriginalSpawnCode, StringComparison.OrdinalIgnoreCase));

                if (!hasMatch)
                {
                    result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                        $"Tu handling.meta no tiene una entrada para '{vehicle.SpawnCode}'. Se usará '{vehicle.SpawnCode.ToUpperInvariant()}' y podría no encontrarse.",
                        vehicle.SpawnCode));
                }
            }
        }

        if (!options.GenerateMissingMetas)
        {
            if (!hasVehiclesMeta)
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                    "No hay vehicles.meta y la generación automática está desactivada."));
            }

            if (!hasVariationsMeta)
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                    "No hay carvariations.meta y la generación automática está desactivada."));
            }

            if (!hasHandlingMeta)
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                    "No hay handling.meta y la generación automática está desactivada."));
            }
        }
        else if (!hasHandlingMeta && project.Vehicles.Count > 0)
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Info,
                "Se generará un handling.meta según el tipo de vehículo (coche o moto). Si el mod trae el suyo, agrégalo al proyecto."));
        }

        if (project.Vehicles.Any(v => v.VehicleType != "VEHICLE_TYPE_CAR" && v.VehicleType != "VEHICLE_TYPE_BIKE"))
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Info,
                "La plantilla de handling generada solo cubre coches y motos. Para barcos, aviones o vehículos especiales usa el handling.meta del mod."));
        }

        var orphanStreamCount = project.ExtraFiles.Count(f => f.IsStream);
        if (orphanStreamCount > 0)
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Info,
                $"{orphanStreamCount} {(orphanStreamCount == 1 ? "archivo" : "archivos")} sin vehículo se incluirán igualmente en stream/."));
        }

        if (project.AudioFiles.Any())
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                "Se incluyeron archivos de audio. Revisa los data_file de audio del fxmanifest si el coche trae sonido propio."));
        }

        foreach (var meta in project.MetaFiles.Where(f => MetaCatalog.Classify(f.FileName) == MetaKind.Other))
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Warning,
                $"'{meta.FileName}' se copiará a data/ pero no se registró como data_file (tipo desconocido)."));
        }

        var duplicates = FindDuplicateOutputNames(project);
        foreach (var duplicate in duplicates)
        {
            result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                $"Hay dos archivos que se copiarían como 'stream/{duplicate}'. Quita uno de ellos."));
        }

        var outputPaths = GetOutputPaths(project, options);
        if (!string.IsNullOrWhiteSpace(options.OutputDirectory))
        {
            if (Directory.Exists(outputPaths.ResourcePath) && !options.Overwrite)
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                    $"La carpeta de salida ya existe: {outputPaths.ResourcePath}"));
            }

            if (options.CreateZip && File.Exists(outputPaths.ZipPath) && !options.Overwrite)
            {
                result.Issues.Add(new ValidationIssue(IssueSeverity.Error,
                    $"El ZIP de salida ya existe: {outputPaths.ZipPath}"));
            }
        }

        return result;
    }

    public BuildResult Build(
        PackProject project,
        BuildOptions options,
        IProgress<BuildProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new BuildResult();
        var validation = Validate(project, options);

        result.Errors.AddRange(validation.Issues
            .Where(i => i.Severity == IssueSeverity.Error)
            .Select(i => i.Message));
        result.Warnings.AddRange(validation.Issues
            .Where(i => i.Severity == IssueSeverity.Warning)
            .Select(i => i.Message));

        if (!validation.IsValid)
        {
            result.Log.Add("La validación encontró errores. No se construyó nada.");
            return result;
        }

        var outputPaths = GetOutputPaths(project, options);
        var resourceDir = outputPaths.ResourcePath;
        var outputDir = Path.GetDirectoryName(resourceDir)!;
        var tempDir = Path.Combine(outputDir, $".{project.ResourceName}_tmp_{Guid.NewGuid():N}");

        var streamFiles = project.Vehicles
            .SelectMany(v => v.Files.Select(f => (Vehicle: (VehicleEntry?)v, File: f)))
            .Concat(project.ExtraFiles.Where(f => f.IsStream).Select(f => (Vehicle: (VehicleEntry?)null, File: f)))
            .ToList();

        var totalSteps = streamFiles.Count + project.MetaFiles.Count + 8;
        var step = 0;

        void Report(string message)
        {
            step++;
            var percent = totalSteps <= 0 ? 0 : Math.Min(99, (int)(step * 100.0 / totalSteps));
            progress?.Report(new BuildProgress { Percent = percent, Message = message });
        }

        try
        {
            Directory.CreateDirectory(outputDir);
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }

            Directory.CreateDirectory(tempDir);
            var streamDir = Path.Combine(tempDir, "stream");
            var dataDir = Path.Combine(tempDir, "data");
            Directory.CreateDirectory(streamDir);
            Directory.CreateDirectory(dataDir);

            result.Log.Add($"Construyendo '{project.ResourceName}'...");

            var writtenStreamNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var vehicle in project.Vehicles)
            {
                var copied = 0;
                foreach (var file in vehicle.Files)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var outputName = GetOutputFileName(vehicle, file);
                    if (!writtenStreamNames.Add(outputName))
                    {
                        throw new InvalidOperationException($"Nombre de archivo duplicado en stream/: {outputName}");
                    }

                    var destination = Path.Combine(streamDir, outputName);
                    File.Copy(file.SourcePath, destination, true);
                    copied++;

                    if (!string.Equals(outputName, file.FileName, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Log.Add($"Renombrado: {file.FileName} -> {outputName}");
                    }

                    Report($"Copiando {outputName}...");
                }

                result.Log.Add($"Vehículo '{vehicle.SpawnCode}': {copied} {(copied == 1 ? "archivo" : "archivos")} en stream/.");
            }

            foreach (var file in project.ExtraFiles.Where(f => f.IsStream))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!writtenStreamNames.Add(file.FileName))
                {
                    throw new InvalidOperationException($"Nombre de archivo duplicado en stream/: {file.FileName}");
                }

                File.Copy(file.SourcePath, Path.Combine(streamDir, file.FileName), true);
                Report($"Copiando {file.FileName}...");
            }

            if (writtenStreamNames.Count == 0)
            {
                throw new InvalidOperationException("No hay archivos para copiar a stream/.");
            }

            var metaOutputs = new List<MetaOutput>();
            var usedMetaNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var meta in project.MetaFiles
                         .OrderBy(f => MetaCatalog.LoadOrder(MetaCatalog.Classify(f.FileName)))
                         .ThenBy(f => f.FileName, StringComparer.OrdinalIgnoreCase))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var kind = MetaCatalog.Classify(meta.FileName);
                var uniqueName = MakeUniqueName(meta.FileName, usedMetaNames);
                File.Copy(meta.SourcePath, Path.Combine(dataDir, uniqueName), true);
                metaOutputs.Add(new MetaOutput($"data/{uniqueName}", kind));
                result.Log.Add($"Meta copiado: data/{uniqueName}");
                Report($"Copiando {uniqueName}...");
            }

            var uploadedKinds = project.MetaFiles
                .Select(f => MetaCatalog.Classify(f.FileName))
                .ToHashSet();

            if (options.GenerateMissingMetas)
            {
                var inspection = MetaInspector.Inspect(project.MetaFiles);

                if (!uploadedKinds.Contains(MetaKind.Vehicles))
                {
                    var xml = MetaGenerator.GenerateVehiclesMeta(project.Vehicles, inspection, options.IncludeVehicleNames);
                    ValidateXml(xml, "vehicles.meta");
                    File.WriteAllText(Path.Combine(dataDir, "vehicles.meta"), xml, Utf8NoBom);
                    metaOutputs.Add(new MetaOutput("data/vehicles.meta", MetaKind.Vehicles));
                    result.Log.Add("Generado: data/vehicles.meta");
                    Report("Generando vehicles.meta...");
                }

                if (!uploadedKinds.Contains(MetaKind.CarVariations))
                {
                    var xml = MetaGenerator.GenerateCarVariationsMeta(project.Vehicles, inspection);
                    ValidateXml(xml, "carvariations.meta");
                    File.WriteAllText(Path.Combine(dataDir, "carvariations.meta"), xml, Utf8NoBom);
                    metaOutputs.Add(new MetaOutput("data/carvariations.meta", MetaKind.CarVariations));
                    result.Log.Add("Generado: data/carvariations.meta");
                    Report("Generando carvariations.meta...");
                }

                if (!uploadedKinds.Contains(MetaKind.Handling))
                {
                    var xml = MetaGenerator.GenerateHandlingMeta(project.Vehicles, inspection);
                    ValidateXml(xml, "handling.meta");
                    File.WriteAllText(Path.Combine(dataDir, "handling.meta"), xml, Utf8NoBom);
                    metaOutputs.Add(new MetaOutput("data/handling.meta", MetaKind.Handling));
                    result.Log.Add("Generado: data/handling.meta");
                    Report("Generando handling.meta...");
                }
            }

            if (options.IncludeVehicleNames)
            {
                var lua = MetaGenerator.GenerateVehicleNamesLua(project.Vehicles);
                File.WriteAllText(Path.Combine(tempDir, "vehicle_names.lua"), lua, Utf8NoBom);
                result.Log.Add("Generado: vehicle_names.lua");
                Report("Generando vehicle_names.lua...");
            }

            var audioPaths = new List<string>();
            var usedAudioNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var audio in project.AudioFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var audioDir = Path.Combine(tempDir, "audio");
                Directory.CreateDirectory(audioDir);
                var uniqueName = MakeUniqueName(audio.FileName, usedAudioNames);
                File.Copy(audio.SourcePath, Path.Combine(audioDir, uniqueName), true);
                audioPaths.Add($"audio/{uniqueName}");
                result.Log.Add($"Audio copiado: audio/{uniqueName}");
                Report($"Copiando {uniqueName}...");
            }

            var manifest = MetaGenerator.GenerateFxManifest(
                project.ResourceName,
                string.IsNullOrWhiteSpace(project.Author) ? "AlezzinMontana.DLL" : project.Author,
                string.IsNullOrWhiteSpace(project.Description) ? "Recurso vehicular generado con Durty Cars Tool" : project.Description,
                metaOutputs,
                audioPaths,
                options.IncludeVehicleNames);

            File.WriteAllText(Path.Combine(tempDir, "fxmanifest.lua"), manifest, Utf8NoBom);
            result.Log.Add("Generado: fxmanifest.lua");

            var readme = MetaGenerator.GenerateReadme(project.ResourceName, project.Vehicles);
            File.WriteAllText(Path.Combine(tempDir, "README.md"), readme, Utf8NoBom);
            result.Log.Add("Generado: README.md");
            Report("Finalizando...");

            if (Directory.Exists(resourceDir))
            {
                Directory.Delete(resourceDir, true);
            }

            Directory.Move(tempDir, resourceDir);
            result.Log.Add($"Recurso creado: {resourceDir}");

            if (options.CreateZip)
            {
                cancellationToken.ThrowIfCancellationRequested();
                CreateZip(resourceDir, outputPaths.ZipPath);
                result.Log.Add($"ZIP creado: {outputPaths.ZipPath}");
            }

            progress?.Report(new BuildProgress { Percent = 100, Message = "¡Recurso construido!" });
            result.Log.Add("¡Listo! Copia la carpeta a resources/ y agrega ensure en server.cfg.");

            var final = new BuildResult
            {
                Success = true,
                ResourcePath = resourceDir,
                ZipPath = options.CreateZip ? outputPaths.ZipPath : null
            };
            final.Log.AddRange(result.Log);
            final.Warnings.AddRange(result.Warnings);
            final.Errors.AddRange(result.Errors);
            return final;
        }
        catch (OperationCanceledException)
        {
            result.Errors.Add("Construcción cancelada.");
            result.Log.Add("Construcción cancelada.");
            return result;
        }
        catch (Exception ex)
        {
            result.Errors.Add(ex.Message);
            result.Log.Add($"Error: {ex.Message}");
            return result;
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, true);
                }
            }
            catch
            {
                // Best effort cleanup.
            }
        }
    }

    public static (string ResourcePath, string ZipPath) GetOutputPaths(PackProject project, BuildOptions options)
    {
        var outputDir = string.IsNullOrWhiteSpace(options.OutputDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Durty Cars Builds")
            : options.OutputDirectory;

        var resourcePath = Path.Combine(outputDir, project.ResourceName);
        var zipPath = Path.Combine(outputDir, project.ResourceName + ".zip");
        return (resourcePath, zipPath);
    }

    public static string GetOutputFileName(VehicleEntry vehicle, PackFile file)
    {
        if (!vehicle.SpawnCodeChanged)
        {
            return file.FileName;
        }

        if (file.Kind == PackFileKind.Model)
        {
            var (root, suffix) = PackFile.SplitHiSuffix(file.BaseName);
            if (string.Equals(root, vehicle.OriginalSpawnCode, StringComparison.OrdinalIgnoreCase))
            {
                return vehicle.SpawnCode + suffix + file.Extension;
            }
        }

        if (file.Kind == PackFileKind.Texture
            && string.Equals(file.BaseName, vehicle.OriginalSpawnCode, StringComparison.OrdinalIgnoreCase))
        {
            return vehicle.SpawnCode + file.Extension;
        }

        return file.FileName;
    }

    private static List<string> FindDuplicateOutputNames(PackProject project)
    {
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var duplicates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var vehicle in project.Vehicles)
        {
            foreach (var file in vehicle.Files)
            {
                var outputName = GetOutputFileName(vehicle, file);
                if (!names.TryAdd(outputName, file.SourcePath))
                {
                    duplicates.Add(outputName);
                }
            }
        }

        foreach (var file in project.ExtraFiles.Where(f => f.IsStream))
        {
            if (!names.TryAdd(file.FileName, file.SourcePath))
            {
                duplicates.Add(file.FileName);
            }
        }

        return duplicates.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static string MakeUniqueName(string fileName, HashSet<string> used)
    {
        if (used.Add(fileName))
        {
            return fileName;
        }

        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var index = 2;
        while (!used.Add($"{name}_{index}{extension}"))
        {
            index++;
        }

        return $"{name}_{index}{extension}";
    }

    private static void ValidateXml(string xml, string fileName)
    {
        try
        {
            XDocument.Parse(xml);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"La plantilla generada de {fileName} no es XML válido: {ex.Message}", ex);
        }
    }

    private static void CreateZip(string resourceDir, string zipPath)
    {
        if (File.Exists(zipPath))
        {
            File.Delete(zipPath);
        }

        var parent = Path.GetDirectoryName(resourceDir)!;
        using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var file in Directory.EnumerateFiles(resourceDir, "*", SearchOption.AllDirectories))
        {
            var entryName = Path.GetRelativePath(parent, file).Replace('\\', '/');
            archive.CreateEntryFromFile(file, entryName, CompressionLevel.Optimal);
        }
    }

    private static readonly UTF8Encoding Utf8NoBom = new(false);
}
