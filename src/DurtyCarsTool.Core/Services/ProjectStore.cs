using System.Text.Json;
using System.Text.Json.Serialization;
using DurtyCarsTool.Core.Models;

namespace DurtyCarsTool.Core.Services;

public static class ProjectStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static void Save(PackProject project, string path)
    {
        var json = JsonSerializer.Serialize(project, Options);
        File.WriteAllText(path, json);
    }

    public static PackProject Load(string path)
    {
        var json = File.ReadAllText(path);
        var project = JsonSerializer.Deserialize<PackProject>(json, Options)
            ?? throw new InvalidOperationException("El archivo de proyecto está vacío o no es válido.");

        foreach (var file in project.AllFiles)
        {
            file.RefreshSize();
        }

        ProjectSynchronizer.Regroup(project);
        return project;
    }
}
