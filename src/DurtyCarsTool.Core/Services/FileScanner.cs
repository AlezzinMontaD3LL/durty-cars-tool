using DurtyCarsTool.Core.Models;

namespace DurtyCarsTool.Core.Services;

public sealed class ScanResult
{
    public List<PackFile> Accepted { get; } = new();
    public List<string> Ignored { get; } = new();
    public List<string> Missing { get; } = new();
}

public static class FileScanner
{
    public static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".yft", ".ytd", ".ydr", ".ydd", ".ybn", ".ycd", ".ymap", ".ytyp", ".ypt", ".yld",
        ".meta", ".awc", ".dat", ".rel"
    };

    private static readonly HashSet<string> IgnoredDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".svn", "__MACOSX", "node_modules"
    };

    private static readonly HashSet<string> IgnoredFileNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "desktop.ini", "thumbs.db"
    };

    public static ScanResult Scan(IEnumerable<string> paths)
    {
        var result = new ScanResult();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            if (File.Exists(path))
            {
                AddFile(path, result, seen);
                continue;
            }

            if (Directory.Exists(path))
            {
                foreach (var file in EnumerateDirectory(path))
                {
                    AddFile(file, result, seen);
                }

                continue;
            }

            result.Missing.Add(path);
        }

        return result;
    }

    private static IEnumerable<string> EnumerateDirectory(string directory)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.Hidden | FileAttributes.System | FileAttributes.ReparsePoint,
            MatchCasing = MatchCasing.CaseInsensitive
        };

        foreach (var file in Directory.EnumerateFiles(directory, "*", options))
        {
            var parent = Path.GetFileName(Path.GetDirectoryName(file));
            if (parent is not null && IgnoredDirectoryNames.Contains(parent))
            {
                continue;
            }

            yield return file;
        }
    }

    private static void AddFile(string path, ScanResult result, HashSet<string> seen)
    {
        var fileName = Path.GetFileName(path);
        if (IgnoredFileNames.Contains(fileName))
        {
            return;
        }

        var extension = Path.GetExtension(path);
        if (!SupportedExtensions.Contains(extension))
        {
            result.Ignored.Add(path);
            return;
        }

        var fullPath = Path.GetFullPath(path);
        if (!seen.Add(fullPath))
        {
            return;
        }

        result.Accepted.Add(PackFile.FromPath(fullPath));
    }
}
