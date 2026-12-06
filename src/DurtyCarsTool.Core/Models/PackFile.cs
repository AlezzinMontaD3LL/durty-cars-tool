using System.Text.Json.Serialization;

namespace DurtyCarsTool.Core.Models;

public enum PackFileKind
{
    Model,
    Texture,
    Drawable,
    Collision,
    OtherStream,
    Meta,
    Audio,
    Other
}

public sealed class PackFile
{
    public string SourcePath { get; set; } = string.Empty;
    public PackFileKind Kind { get; set; }
    public long Size { get; set; }

    [JsonIgnore]
    public string FileName => Path.GetFileName(SourcePath);

    [JsonIgnore]
    public string Extension => Path.GetExtension(FileName).ToLowerInvariant();

    [JsonIgnore]
    public string BaseName => Path.GetFileNameWithoutExtension(FileName);

    [JsonIgnore]
    public bool IsStream => Kind is PackFileKind.Model or PackFileKind.Texture or PackFileKind.Drawable
        or PackFileKind.Collision or PackFileKind.OtherStream;

    [JsonIgnore]
    public bool IsMeta => Kind == PackFileKind.Meta;

    [JsonIgnore]
    public bool IsAudio => Kind == PackFileKind.Audio;

    public static PackFile FromPath(string path)
    {
        var info = new FileInfo(path);
        return new PackFile
        {
            SourcePath = info.FullName,
            Kind = Classify(info.Extension),
            Size = info.Exists ? info.Length : 0
        };
    }

    public void RefreshSize()
    {
        try
        {
            var info = new FileInfo(SourcePath);
            if (info.Exists)
            {
                Size = info.Length;
            }
        }
        catch
        {
            // A missing source file is reported by validation; size can stay stale.
        }
    }

    public static PackFileKind Classify(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".yft" => PackFileKind.Model,
            ".ytd" => PackFileKind.Texture,
            ".ydr" or ".ydd" => PackFileKind.Drawable,
            ".ybn" => PackFileKind.Collision,
            ".ycd" or ".ymap" or ".ytyp" or ".ypt" or ".yld" => PackFileKind.OtherStream,
            ".meta" => PackFileKind.Meta,
            ".awc" or ".dat" or ".rel" => PackFileKind.Audio,
            _ => PackFileKind.Other
        };
    }

    public static bool IsHiModelName(string baseName)
    {
        return baseName.EndsWith("_hi", StringComparison.OrdinalIgnoreCase)
            || baseName.EndsWith("+hi", StringComparison.OrdinalIgnoreCase);
    }

    public static (string Root, string Suffix) SplitHiSuffix(string baseName)
    {
        if (baseName.EndsWith("_hi", StringComparison.OrdinalIgnoreCase))
        {
            return (baseName[..^3], baseName[^3..]);
        }

        if (baseName.EndsWith("+hi", StringComparison.OrdinalIgnoreCase))
        {
            return (baseName[..^3], baseName[^3..]);
        }

        return (baseName, string.Empty);
    }
}
