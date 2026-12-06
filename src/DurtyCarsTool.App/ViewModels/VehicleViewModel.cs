using System.Collections.ObjectModel;
using DurtyCarsTool.Core.Models;
using DurtyCarsTool.Core.Services;

namespace DurtyCarsTool.App.ViewModels;

public enum VehicleHealth
{
    Ok,
    Warning,
    Error
}

public sealed class VehicleViewModel : ObservableObject
{
    private readonly MainViewModel _main;

    public VehicleViewModel(VehicleEntry entry, MainViewModel main)
    {
        Entry = entry;
        _main = main;
        RemoveCommand = new RelayCommand(() => _main.RemoveVehicle(this));
        RefreshFiles();
    }

    public VehicleEntry Entry { get; }
    public ObservableCollection<PackFileViewModel> Files { get; } = new();
    public RelayCommand RemoveCommand { get; }

    public string SpawnCode
    {
        get => Entry.SpawnCode;
        set
        {
            var sanitized = NameUtils.SanitizeSpawnCode(value);
            if (string.Equals(Entry.SpawnCode, sanitized, StringComparison.Ordinal))
            {
                if (!string.Equals(value, sanitized, StringComparison.Ordinal))
                {
                    OnPropertyChanged();
                }

                return;
            }

            Entry.SpawnCode = sanitized;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SpawnCodeChanged));
            OnPropertyChanged(nameof(Health));
            OnPropertyChanged(nameof(StatusText));
            _main.OnVehicleChanged(this);
        }
    }

    public string OriginalSpawnCode => Entry.OriginalSpawnCode;

    public bool SpawnCodeChanged => Entry.SpawnCodeChanged;

    public string DisplayName
    {
        get => Entry.DisplayName;
        set
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (Entry.DisplayName == trimmed)
            {
                return;
            }

            Entry.DisplayName = trimmed;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Health));
            OnPropertyChanged(nameof(StatusText));
            _main.OnVehicleChanged(this);
        }
    }

    public string Make
    {
        get => Entry.Make;
        set
        {
            var trimmed = string.IsNullOrWhiteSpace(value) ? "Durty" : value.Trim();
            if (Entry.Make == trimmed)
            {
                return;
            }

            Entry.Make = trimmed;
            OnPropertyChanged();
            _main.OnVehicleChanged(this);
        }
    }

    public string VehicleClass
    {
        get => Entry.VehicleClass;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || Entry.VehicleClass == value)
            {
                return;
            }

            Entry.VehicleClass = value;
            OnPropertyChanged();
            _main.OnVehicleChanged(this);
        }
    }

    public string VehicleType
    {
        get => Entry.VehicleType;
        set
        {
            if (string.IsNullOrWhiteSpace(value) || Entry.VehicleType == value)
            {
                return;
            }

            var oldType = Entry.VehicleType;
            var oldAudioDefault = NameUtils.DefaultAudioForType(oldType, Entry.SpawnCode);
            var oldClassDefault = NameUtils.DefaultClassForType(oldType);
            var oldLayoutDefault = NameUtils.DefaultLayoutForType(oldType, Entry.SpawnCode);

            Entry.VehicleType = value;

            if (string.IsNullOrWhiteSpace(Entry.AudioHash)
                || string.Equals(Entry.AudioHash, oldAudioDefault, StringComparison.OrdinalIgnoreCase))
            {
                Entry.AudioHash = NameUtils.DefaultAudioForType(value, Entry.SpawnCode);
                OnPropertyChanged(nameof(AudioHash));
            }

            if (string.Equals(Entry.VehicleClass, oldClassDefault, StringComparison.OrdinalIgnoreCase))
            {
                Entry.VehicleClass = NameUtils.DefaultClassForType(value);
                OnPropertyChanged(nameof(VehicleClass));
            }

            if (string.IsNullOrWhiteSpace(Entry.Layout)
                || string.Equals(Entry.Layout, oldLayoutDefault, StringComparison.OrdinalIgnoreCase))
            {
                Entry.Layout = NameUtils.DefaultLayoutForType(value, Entry.SpawnCode);
                OnPropertyChanged(nameof(Layout));
            }

            OnPropertyChanged();
            _main.OnVehicleChanged(this);
        }
    }

    public string Layout
    {
        get => Entry.Layout;
        set
        {
            var trimmed = string.IsNullOrWhiteSpace(value) ? "LAYOUT_STANDARD" : value.Trim();
            if (Entry.Layout == trimmed)
            {
                return;
            }

            Entry.Layout = trimmed;
            OnPropertyChanged();
            _main.OnVehicleChanged(this);
        }
    }

    public string AudioHash
    {
        get => Entry.AudioHash;
        set
        {
            var trimmed = string.IsNullOrWhiteSpace(value) ? NameUtils.DefaultAudioForType(Entry.VehicleType, Entry.SpawnCode) : value.Trim();
            if (Entry.AudioHash == trimmed)
            {
                return;
            }

            Entry.AudioHash = trimmed;
            OnPropertyChanged();
            _main.OnVehicleChanged(this);
        }
    }

    public bool IsSpawnCodeEditable => _main.IsSpawnCodeEditable;

    public bool HasMainModel => Entry.HasMainModel;
    public bool HasMainTexture => Entry.HasMainTexture;
    public int FileCount => Entry.FileCount;
    public string FileCountText => $"{FileCount} archivo{(FileCount == 1 ? string.Empty : "s")}";

    public VehicleHealth Health
    {
        get
        {
            if (!NameUtils.IsValidSpawnCode(Entry.SpawnCode) || !Entry.HasMainModel)
            {
                return VehicleHealth.Error;
            }

            if (!Entry.HasMainTexture || string.IsNullOrWhiteSpace(Entry.DisplayName))
            {
                return VehicleHealth.Warning;
            }

            return VehicleHealth.Ok;
        }
    }

    public string StatusText
    {
        get
        {
            if (!NameUtils.IsValidSpawnCode(Entry.SpawnCode))
            {
                return "Spawn inválido";
            }

            if (!Entry.HasMainModel)
            {
                return "Falta el .yft";
            }

            if (!Entry.HasMainTexture)
            {
                return "Falta el .ytd";
            }

            if (string.IsNullOrWhiteSpace(Entry.DisplayName))
            {
                return "Sin nombre visible";
            }

            return "Listo";
        }
    }

    public void RefreshFiles()
    {
        Files.Clear();
        var mainModel = Entry.MainModel?.SourcePath;
        var mainTexture = Entry.MainTexture?.SourcePath;

        foreach (var file in Entry.Files)
        {
            var isMain = string.Equals(file.SourcePath, mainModel, StringComparison.OrdinalIgnoreCase)
                || string.Equals(file.SourcePath, mainTexture, StringComparison.OrdinalIgnoreCase);
            Files.Add(new PackFileViewModel(file, isMain, f => _main.RemoveFile(f)));
        }

        OnPropertyChanged(nameof(FileCount));
        OnPropertyChanged(nameof(FileCountText));
        OnPropertyChanged(nameof(HasMainModel));
        OnPropertyChanged(nameof(HasMainTexture));
        OnPropertyChanged(nameof(Health));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(SpawnCodeChanged));
        OnPropertyChanged(nameof(OriginalSpawnCode));
    }

    public void RefreshEditableState()
    {
        OnPropertyChanged(nameof(IsSpawnCodeEditable));
    }

    public void RefreshAll()
    {
        OnPropertyChanged(string.Empty);
    }
}
