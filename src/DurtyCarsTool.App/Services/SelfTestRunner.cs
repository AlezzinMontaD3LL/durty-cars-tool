using System.IO;
using System.Text;
using DurtyCarsTool.Core.Models;
using DurtyCarsTool.Core.Services;

namespace DurtyCarsTool.App.Services;

public static class SelfTestRunner
{
    public static int Run(out string log)
    {
        var output = new StringBuilder();
        var root = Path.Combine(
            Path.GetTempPath(),
            "DurtyCarsTool",
            "selftest-" + Guid.NewGuid().ToString("N"));

        try
        {
            var input = Path.Combine(root, "input");
            var builds = Path.Combine(root, "builds");
            Directory.CreateDirectory(input);
            Directory.CreateDirectory(builds);

            WriteDummy(Path.Combine(input, "selftest_car.yft"), 64 * 1024);
            WriteDummy(Path.Combine(input, "selftest_car_hi.yft"), 32 * 1024);
            WriteDummy(Path.Combine(input, "selftest_car.ytd"), 48 * 1024);
            WriteDummy(Path.Combine(input, "selftest_car_mods.ydr"), 16 * 1024);

            var scan = FileScanner.Scan(new[] { input });
            output.AppendLine($"Archivos aceptados: {scan.Accepted.Count}");
            if (scan.Accepted.Count != 4)
            {
                output.AppendLine("FALLO: se esperaban 4 archivos aceptados.");
                return 1;
            }

            var project = new PackProject
            {
                ResourceName = "selftest_pack",
                Author = "Selftest",
                Description = "Prueba automática"
            };

            ProjectSynchronizer.AddScannedFiles(project, scan.Accepted);
            output.AppendLine($"Vehículos detectados: {project.Vehicles.Count}");
            if (project.Vehicles.Count != 1)
            {
                output.AppendLine("FALLO: se esperaba 1 vehículo.");
                return 1;
            }

            var vehicle = project.Vehicles[0];
            if (!vehicle.HasMainModel || !vehicle.HasMainTexture)
            {
                output.AppendLine("FALLO: no se detectó el modelo o la textura principal.");
                return 1;
            }

            vehicle.DisplayName = "Selftest Car";
            vehicle.Make = "Durty";

            var options = new BuildOptions
            {
                OutputDirectory = builds,
                CreateZip = true,
                GenerateMissingMetas = true,
                IncludeVehicleNames = true,
                Overwrite = true
            };

            var validation = new ResourceBuilder().Validate(project, options);
            output.AppendLine($"Validación: {validation.ErrorCount} error(es), {validation.WarningCount} aviso(s)"); // Selftest diagnostics.
            if (!validation.IsValid)
            {
                foreach (var issue in validation.Issues)
                {
                    output.AppendLine($"  [{issue.Severity}] {issue.Message}");
                }

                output.AppendLine("FALLO: la validación reportó errores.");
                return 1;
            }

            var result = new ResourceBuilder().Build(project, options);
            output.AppendLine($"Construcción: {(result.Success ? "OK" : "FALLÓ")}");
            foreach (var line in result.Log)
            {
                output.AppendLine("  " + line);
            }

            if (!result.Success || string.IsNullOrWhiteSpace(result.ResourcePath))
            {
                foreach (var error in result.Errors)
                {
                    output.AppendLine("  " + error);
                }

                output.AppendLine("FALLO: la construcción no terminó correctamente.");
                return 1;
            }

            var resourcePath = result.ResourcePath;
            var expected = new[]
            {
                "fxmanifest.lua",
                "vehicle_names.lua",
                "README.md",
                Path.Combine("stream", "selftest_car.yft"),
                Path.Combine("stream", "selftest_car_hi.yft"),
                Path.Combine("stream", "selftest_car.ytd"),
                Path.Combine("stream", "selftest_car_mods.ydr"),
                Path.Combine("data", "vehicles.meta"),
                Path.Combine("data", "carvariations.meta"),
                Path.Combine("data", "handling.meta")
            };

            foreach (var relative in expected)
            {
                var path = Path.Combine(resourcePath, relative);
                if (!File.Exists(path))
                {
                    output.AppendLine($"FALLO: falta {relative}.");
                    return 1;
                }
            }

            if (string.IsNullOrWhiteSpace(result.ZipPath) || !File.Exists(result.ZipPath))
            {
                output.AppendLine("FALLO: no se creó el ZIP.");
                return 1;
            }

            output.AppendLine("Renombrado de spawn...");
            vehicle.SpawnCode = "selftest_car_renamed";
            var renamedOptions = new BuildOptions
            {
                OutputDirectory = Path.Combine(root, "builds-renamed"),
                CreateZip = false,
                GenerateMissingMetas = true,
                IncludeVehicleNames = true,
                Overwrite = true
            };

            var renamed = new ResourceBuilder().Build(project, renamedOptions);
            if (!renamed.Success || string.IsNullOrWhiteSpace(renamed.ResourcePath))
            {
                output.AppendLine("FALLO: la construcción con spawn renombrado no terminó.");
                return 1;
            }

            if (!File.Exists(Path.Combine(renamed.ResourcePath, "stream", "selftest_car_renamed.yft")))
            {
                output.AppendLine("FALLO: el .yft no se renombró con el nuevo spawn.");
                return 1;
            }

            if (!File.Exists(Path.Combine(renamed.ResourcePath, "stream", "selftest_car_renamed_hi.yft")))
            {
                output.AppendLine("FALLO: el _hi.yft no se renombró con el nuevo spawn.");
                return 1;
            }

            output.AppendLine("TODAS LAS PRUEBAS PASARON");
            return 0;
        }
        catch (Exception ex)
        {
            output.AppendLine("EXCEPCIÓN: " + ex);
            return 1;
        }
        finally
        {
            try
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
            catch
            {
                // The temp folder can remain if a file is still locked; it is harmless.
            }

            log = output.ToString();
            try
            {
                File.WriteAllText(
                    Path.Combine(Path.GetTempPath(), "DurtyCarsTool-selftest.log"),
                    log);
            }
            catch
            {
                // Diagnostics are best-effort.
            }
        }
    }

    private static void WriteDummy(string path, int size)
    {
        using var stream = File.Create(path);
        stream.SetLength(size);
    }
}
