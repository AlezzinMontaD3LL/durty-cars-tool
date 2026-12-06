using System.Globalization;
using DurtyCarsTool.Core.Models;

namespace DurtyCarsTool.App.ViewModels;

public sealed class PackFileViewModel : ObservableObject
{
    private readonly Action<PackFile> _remove;

    public PackFileViewModel(PackFile file, bool isMain, Action<PackFile> remove)
    {
        File = file;
        IsMain = isMain;
        _remove = remove;
        RemoveCommand = new RelayCommand(() => _remove(File));
    }

    public PackFile File { get; }
    public bool IsMain { get; }
    public RelayCommand RemoveCommand { get; }

    public string Name => File.FileName;
    public string FullPath => File.SourcePath;
    public PackFileKind Kind => File.Kind;
    public string BadgeText => File.Extension switch
    {
        ".yft" => "YFT",
        ".ytd" => "YTD",
        ".ydr" => "YDR",
        ".ybn" => "YBN",
        ".ydd" => "YDD",
        ".meta" => "META",
        ".awc" or ".dat" or ".rel" => "AUDIO",
        _ => File.Extension.TrimStart('.').ToUpperInvariant()
    };

    public string RoleText => IsMain
        ? "PRINCIPAL"
        : File.Kind switch
        {
            PackFileKind.Meta => "META",
            PackFileKind.Audio => "AUDIO",
            _ => string.Empty
        };

    public string SizeText
    {
        get
        {
            var size = File.Size;
            if (size >= 1024 * 1024)
            {
                return (size / (1024.0 * 1024.0)).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
            }

            if (size >= 1024)
            {
                return (size / 1024.0).ToString("0", CultureInfo.InvariantCulture) + " KB";
            }

            return size.ToString(CultureInfo.InvariantCulture) + " B";
        }
    }

    public string Tooltip => $"{FullPath}\n{SizeText}";
}
