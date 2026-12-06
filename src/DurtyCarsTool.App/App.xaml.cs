using System.IO;
using System.Windows;
using System.Windows.Threading;
using DurtyCarsTool.App.Services;
using DurtyCarsTool.App.Views;

namespace DurtyCarsTool.App;

public partial class App : Application
{
    private static readonly string DiagnosticLogPath =
        Path.Combine(Path.GetTempPath(), "DurtyCarsTool-ui.log");

    private string? _screenshotPath;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _screenshotPath = GetOptionValue(e.Args, "--screenshot");
        var loadPath = GetOptionValue(e.Args, "--load");
        var selftest = HasFlag(e.Args, "--selftest");
        var demo = HasFlag(e.Args, "--demo");
        var uiBuild = HasFlag(e.Args, "--uibuild");

        ResetDiagnosticLog();
        Log($"Inicio. Args: {string.Join(" ", e.Args)}");

        DispatcherUnhandledException += (_, args) =>
        {
            Log("Excepción no controlada: " + args.Exception);
        };

        try
        {
            if (selftest)
            {
                Log("Ejecutando selftest...");
                var exitCode = SelfTestRunner.Run(out var log);
                Log(log);
                Shutdown(exitCode);
                return;
            }

            var settings = AppSettings.Load();
            Log("Ajustes cargados.");

            if (uiBuild)
            {
                settings.OutputDirectory = Path.Combine(
                    Path.GetTempPath(),
                    "DurtyCarsTool",
                    "ui-build-" + Guid.NewGuid().ToString("N"));
                settings.CreateZip = true;
                settings.OpenFolderAfterBuild = false;
            }

            var window = new MainWindow(settings);
            MainWindow = window;
            Log("MainWindow creada.");

            if (uiBuild || !string.IsNullOrWhiteSpace(_screenshotPath))
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                window.SkipClosePrompt = true;
                window.SkipSettingsSave = true;
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Width = 1380;
                window.Height = 860;
                window.Left = 40;
                window.Top = 40;

                if (demo && !uiBuild)
                {
                    window.LoadDemoProject();
                    Log($"Demo cargada. Vehículos: {window.ViewModel.Vehicles.Count}.");
                }
            }

            Log("Mostrando ventana...");
            window.Show();
            Log($"Ventana visible. {window.ActualWidth}x{window.ActualHeight}.");

            if (!string.IsNullOrWhiteSpace(loadPath))
            {
                if (Directory.Exists(loadPath) || File.Exists(loadPath))
                {
                    window.ViewModel.AddPaths(new[] { loadPath });
                    Log($"Carpeta cargada: {loadPath}. Vehículos: {window.ViewModel.Vehicles.Count}.");
                }
                else
                {
                    Log($"No se encontró la ruta para --load: {loadPath}");
                }
            }

            if (uiBuild)
            {
                window.LoadDemoProject();
                Log($"Demo cargada. Vehículos: {window.ViewModel.Vehicles.Count}.");

                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await Task.Delay(300);
                Log("Ejecutando construcción desde la UI...");
                window.ViewModel.BuildCommand.Execute(null);

                var deadline = DateTime.UtcNow.AddSeconds(60);
                while (window.ViewModel.IsBuilding && DateTime.UtcNow < deadline)
                {
                    await Task.Delay(100);
                }

                await Task.Delay(350);
                window.UpdateLayout();

                var resourcePath = window.ViewModel.LastBuildPath;
                var zipPath = window.ViewModel.LastZipPath;
                var success = !string.IsNullOrWhiteSpace(resourcePath) && Directory.Exists(resourcePath);
                Log($"UI build: success={success} status='{window.ViewModel.StatusText}' " +
                    $"resource='{resourcePath}' zip='{zipPath}'");

                foreach (var entry in window.ViewModel.Logs)
                {
                    Log($"  [{entry.Level}] {entry.Message}");
                }

                if (!string.IsNullOrWhiteSpace(_screenshotPath))
                {
                    Log($"Capturando en {_screenshotPath}...");
                    window.CaptureScreenshot(_screenshotPath);
                    Log("Captura guardada.");
                }

                window.Close();
                Log("Ventana cerrada.");
                Shutdown(success ? 0 : 1);
                return;
            }

            if (!string.IsNullOrWhiteSpace(_screenshotPath))
            {
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await Task.Delay(600);
                window.UpdateLayout();
                Log($"Capturando en {_screenshotPath}...");
                window.CaptureScreenshot(_screenshotPath);
                Log("Captura guardada.");
                window.SkipClosePrompt = true;
                window.Close();
                Log("Ventana cerrada.");
                Shutdown(0);
            }
        }
        catch (Exception ex)
        {
            Log("ERROR: " + ex);
            try
            {
                if (string.IsNullOrWhiteSpace(_screenshotPath) && !uiBuild)
                {
                    ConfirmDialog.Ask(
                        null,
                        "Error al iniciar",
                        ex.Message,
                        "Cerrar",
                        string.Empty,
                        showCancel: false);
                }
            }
            catch
            {
                // Never let the error path crash the app before Shutdown.
            }

            Shutdown(1);
        }
    }

    private static bool HasFlag(string[] args, string flag) =>
        args.Any(a => string.Equals(a, flag, StringComparison.OrdinalIgnoreCase));

    private static string? GetOptionValue(string[] args, string option)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], option, StringComparison.OrdinalIgnoreCase))
            {
                return i + 1 < args.Length ? args[i + 1] : null;
            }

            if (args[i].StartsWith(option + "=", StringComparison.OrdinalIgnoreCase))
            {
                return args[i][(option.Length + 1)..];
            }
        }

        return null;
    }

    private static void ResetDiagnosticLog()
    {
        try
        {
            File.WriteAllText(DiagnosticLogPath, string.Empty);
        }
        catch
        {
            // Diagnostics are best-effort.
        }
    }

    private static void Log(string message)
    {
        try
        {
            File.AppendAllText(DiagnosticLogPath, $"{DateTime.Now:HH:mm:ss.fff} {message}{Environment.NewLine}");
        }
        catch
        {
            // Diagnostics are best-effort.
        }
    }
}
