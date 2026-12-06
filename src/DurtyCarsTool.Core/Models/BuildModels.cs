namespace DurtyCarsTool.Core.Models;

public enum IssueSeverity
{
    Info,
    Warning,
    Error
}

public sealed record ValidationIssue(IssueSeverity Severity, string Message, string? VehicleSpawnCode = null);

public sealed class ValidationResult
{
    public List<ValidationIssue> Issues { get; } = new();
    public bool IsValid => Issues.All(i => i.Severity != IssueSeverity.Error);
    public int ErrorCount => Issues.Count(i => i.Severity == IssueSeverity.Error);
    public int WarningCount => Issues.Count(i => i.Severity == IssueSeverity.Warning);
}

public sealed class BuildOptions
{
    public string OutputDirectory { get; set; } = string.Empty;
    public bool CreateZip { get; set; }
    public bool GenerateMissingMetas { get; set; } = true;
    public bool IncludeVehicleNames { get; set; } = true;
    public bool Overwrite { get; set; }
}

public sealed class BuildProgress
{
    public int Percent { get; init; }
    public string Message { get; init; } = string.Empty;
}

public sealed class BuildResult
{
    public bool Success { get; init; }
    public string? ResourcePath { get; init; }
    public string? ZipPath { get; init; }
    public List<string> Log { get; } = new();
    public List<string> Warnings { get; } = new();
    public List<string> Errors { get; } = new();
}
