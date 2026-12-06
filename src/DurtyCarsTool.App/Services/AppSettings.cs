using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;

namespace DurtyCarsTool.App.Services;

public sealed class AppSettings
{
    public double WindowWidth { get; set; } = 1380;
    public double WindowHeight { get; set; } = 860;
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public WindowState WindowState { get; set; } = WindowState.Normal;
    public string OutputDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Durty Cars Builds");
    public bool CreateZip { get; set; }
    public bool OpenFolderAfterBuild { get; set; } = true;
    public bool GenerateMissingMetas { get; set; } = true;
    public bool IncludeVehicleNames { get; set; } = true;
    public string Author { get; set; } = "AlezzinMontana.DLL";
    public string LastProjectPath { get; set; } = string.Empty;
    public string LastBuildPath { get; set; } = string.Empty;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string SettingsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DurtyCarsTool");

    public static string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, Options);
                if (settings is not null)
                {
                    if (string.IsNullOrWhiteSpace(settings.OutputDirectory))
                    {
                        settings.OutputDirectory = Path.Combine(
                            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Durty Cars Builds");
                    }

                    return settings;
                }
            }
        }
        catch
        {
            // Corrupt or unreadable settings fall back to defaults.
        }

        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            var json = JsonSerializer.Serialize(this, Options);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // Settings are a convenience; never crash the app for them.
        }
    }
}
