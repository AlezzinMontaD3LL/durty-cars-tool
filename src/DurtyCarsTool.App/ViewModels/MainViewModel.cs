using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using DurtyCarsTool.App.Services;
using DurtyCarsTool.Core.Models;
using DurtyCarsTool.Core.Services;
using Microsoft.Win32;

namespace DurtyCarsTool.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private readonly ResourceBuilder _builder = new();
    private PackProject _project;
    private VehicleViewModel? _selectedVehicle;
    private string? _projectPath;
    private bool _isDirty;
    private bool _isBuilding;
    private double _buildProgress;
    private string _buildStatus = string.Empty;
    private string _statusText = "Listo";
    private string? _lastBuildPath;
    private string? _lastZipPath;
    private bool _hasErrors;
    private bool _hasWarnings;
    private CancellationTokenSource? _cancellation;

    public MainViewModel(AppSettings settings)
    {
        _settings = settings;
        _project = new PackProject
        {
            ResourceName = "mi_pack_vehiculos",
            Author = string.IsNullOrWhiteSpace(settings.Author) ? "Tu Nombre" : settings.Author,
            Description = "Recurso vehicular generado con Durty Cars Tool"
        };

        VehicleClasses = new[]
        {
            new OptionItem("VC_COMPACT", "Compacto"),
            new OptionItem("VC_SEDAN", "Sedán"),
            new OptionItem("VC_SUV", "SUV"),
            new OptionItem("VC_COUPE", "Coupé"),
            new OptionItem("VC_MUSCLE", "Muscle"),
            new OptionItem("VC_SPORT_CLASSIC", "Deportivo clásico"),
            new OptionItem("VC_SPORT", "Deportivo"),
            new OptionItem("VC_SUPER", "Superdeportivo"),
            new OptionItem("VC_MOTORCYCLE", "Motocicleta"),
            new OptionItem("VC_OFF_ROAD", "Todoterreno"),
            new OptionItem("VC_INDUSTRIAL", "Industrial"),
            new OptionItem("VC_UTILITY", "Utilitario"),
            new OptionItem("VC_VAN", "Van"),
            new OptionItem("VC_CYCLE", "Bicicleta"),
            new OptionItem("VC_BOAT", "Lancha"),
            new OptionItem("VC_HELICOPTER", "Helicóptero"),
            new OptionItem("VC_PLANE", "Avión"),
            new OptionItem("VC_SERVICE", "Servicio"),
            new OptionItem("VC_EMERGENCY", "Emergencia"),
            new OptionItem("VC_MILITARY", "Militar"),
            new OptionItem("VC_COMMERCIAL", "Comercial"),
            new OptionItem("VC_TRAIN", "Tren"),
            new OptionItem("VC_TRAILER", "Remolque"),
            new OptionItem("VC_OPEN_WHEEL", "Monoplaza")
        };

        VehicleTypes = new[]
        {
            new OptionItem("VEHICLE_TYPE_CAR", "Coche"),
            new OptionItem("VEHICLE_TYPE_BIKE", "Moto"),
            new OptionItem("VEHICLE_TYPE_BICYCLE", "Bicicleta"),
            new OptionItem("VEHICLE_TYPE_QUADBIKE", "Cuatrimoto"),
            new OptionItem("VEHICLE_TYPE_BOAT", "Lancha"),
            new OptionItem("VEHICLE_TYPE_HELI", "Helicóptero"),
            new OptionItem("VEHICLE_TYPE_PLANE", "Avión"),
            new OptionItem("VEHICLE_TYPE_TRAILER", "Remolque"),
            new OptionItem("VEHICLE_TYPE_TRAIN", "Tren"),
            new OptionItem("VEHICLE_TYPE_SUBMARINE", "Submarino"),
            new OptionItem("VEHICLE_TYPE_BLIMP", "Dirigible"),
            new OptionItem("VEHICLE_TYPE_AUTOGYRO", "Autogiro")
        };

        AddFilesCommand = new RelayCommand(AddFiles, () => !IsBuilding);
        AddFolderCommand = new RelayCommand(AddFolder, () => !IsBuilding);
        ClearCommand = new RelayCommand(ClearProject, () => !IsBuilding && _project.TotalFileCount > 0);
        BuildCommand = new RelayCommand(async () => await BuildAsync(), () => CanBuild);
        BrowseOutputCommand = new RelayCommand(BrowseOutput, () => !IsBuilding);
        SaveProjectCommand = new RelayCommand(SaveProject, () => !IsBuilding);
        OpenProjectCommand = new RelayCommand(OpenProject, () => !IsBuilding);
        NewProjectCommand = new RelayCommand(NewProject, () => !IsBuilding);
        OpenBuildFolderCommand = new RelayCommand(OpenBuildFolder, () => HasBuildResult);
        CancelBuildCommand = new RelayCommand(CancelBuild, () => IsBuilding);
        ClearLogCommand = new RelayCommand(() => Logs.Clear());

        AddLog(LogLevel.Muted, "Durty Cars Tool v1.0.0");
        AddLog(LogLevel.Info, "Agrega archivos .yft, .ytd, .ydr o una carpeta completa para empezar.");

        RefreshValidation();
    }

    public Func<string, string, bool>? ConfirmAction { get; set; }
    public Action<string, string>? MessageAction { get; set; }

    public ObservableCollection<VehicleViewModel> Vehicles { get; } = new();
    public ObservableCollection<PackFileViewModel> PackFiles { get; } = new();
    public ObservableCollection<ValidationIssue> Issues { get; } = new();
    public ObservableCollection<LogEntry> Logs { get; } = new();

    public IReadOnlyList<OptionItem> VehicleClasses { get; }
    public IReadOnlyList<OptionItem> VehicleTypes { get; }

    public RelayCommand AddFilesCommand { get; }
    public RelayCommand AddFolderCommand { get; }
    public RelayCommand ClearCommand { get; }
    public RelayCommand BuildCommand { get; }
    public RelayCommand BrowseOutputCommand { get; }
    public RelayCommand SaveProjectCommand { get; }
    public RelayCommand OpenProjectCommand { get; }
    public RelayCommand NewProjectCommand { get; }
    public RelayCommand OpenBuildFolderCommand { get; }
    public RelayCommand CancelBuildCommand { get; }
    public RelayCommand ClearLogCommand { get; }

    public string ResourceName
    {
        get => _project.ResourceName;
        set
        {
            var sanitized = NameUtils.SanitizeResourceName(value);
            if (_project.ResourceName == sanitized)
            {
                if (!string.Equals(value, sanitized, StringComparison.Ordinal))
                {
                    OnPropertyChanged();
                }

                return;
            }

            _project.ResourceName = sanitized;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OutputPathPreview));
            OnPropertyChanged(nameof(WindowTitle));
            MarkDirty();
            RefreshValidation();
        }
    }

    public string Author
    {
        get => _project.Author;
        set
        {
            var trimmed = value ?? string.Empty;
            if (_project.Author == trimmed)
            {
                return;
            }

            _project.Author = trimmed;
            _settings.Author = trimmed;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    public string Description
    {
        get => _project.Description;
        set
        {
            var trimmed = value ?? string.Empty;
            if (_project.Description == trimmed)
            {
                return;
            }

            _project.Description = trimmed;
            OnPropertyChanged();
            MarkDirty();
        }
    }

    public VehicleViewModel? SelectedVehicle
    {
        get => _selectedVehicle;
        set
        {
            if (ReferenceEquals(_selectedVehicle, value))
            {
                return;
            }

            _selectedVehicle = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSelectedVehicle));
            OnPropertyChanged(nameof(SelectedVehicleTitle));
        }
    }

    public bool HasSelectedVehicle => SelectedVehicle is not null;
    public string SelectedVehicleTitle => SelectedVehicle is null
        ? "Ningún vehículo seleccionado"
        : string.IsNullOrWhiteSpace(SelectedVehicle.DisplayName)
            ? SelectedVehicle.SpawnCode
            : SelectedVehicle.DisplayName;
    public bool HasVehicles => Vehicles.Count > 0;
    public bool HasPackFiles => PackFiles.Count > 0;
    public int VehicleCount => Vehicles.Count;
    public int FileCount => _project.TotalFileCount;
    public int MetaCount => _project.MetaFiles.Count;
    public int ExtraCount => _project.ExtraFiles.Count;
    public string ProjectSubtitle => $"{VehicleCount} vehículo{(VehicleCount == 1 ? string.Empty : "s")} · {FileCount} archivo{(FileCount == 1 ? string.Empty : "s")}";
    public string ProjectTitle => string.IsNullOrWhiteSpace(ResourceName) ? "Sin nombre" : ResourceName;

    public string OutputDirectory
    {
        get => _settings.OutputDirectory;
        set
        {
            if (_settings.OutputDirectory == value)
            {
                return;
            }

            _settings.OutputDirectory = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(OutputPathPreview));
            RefreshValidation();
        }
    }

    public string OutputPathPreview => string.IsNullOrWhiteSpace(OutputDirectory)
        ? string.Empty
        : Path.Combine(OutputDirectory, string.IsNullOrWhiteSpace(ResourceName) ? "mi_pack_vehiculos" : ResourceName);

    public bool CreateZip
    {
        get => _settings.CreateZip;
        set
        {
            if (_settings.CreateZip == value)
            {
                return;
            }

            _settings.CreateZip = value;
            OnPropertyChanged();
            RefreshValidation();
        }
    }

    public bool OpenFolderAfterBuild
    {
        get => _settings.OpenFolderAfterBuild;
        set
        {
            if (_settings.OpenFolderAfterBuild == value)
            {
                return;
            }

            _settings.OpenFolderAfterBuild = value;
            OnPropertyChanged();
        }
    }

    public bool GenerateMissingMetas
    {
        get => _settings.GenerateMissingMetas;
        set
        {
            if (_settings.GenerateMissingMetas == value)
            {
                return;
            }

            _settings.GenerateMissingMetas = value;
            OnPropertyChanged();
            RefreshValidation();
        }
    }

    public bool IncludeVehicleNames
    {
        get => _settings.IncludeVehicleNames;
        set
        {
            if (_settings.IncludeVehicleNames == value)
            {
                return;
            }

            _settings.IncludeVehicleNames = value;
            OnPropertyChanged();
            RefreshValidation();
        }
    }

    public bool IsDirty
    {
        get => _isDirty;
        private set
        {
            if (_isDirty == value)
            {
                return;
            }

            _isDirty = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(WindowTitle));
        }
    }

    public string WindowTitle => $"Durty Cars Tool — {ProjectTitle}{(IsDirty ? " *" : string.Empty)}";

    public bool IsBuilding
    {
        get => _isBuilding;
        private set
        {
            if (_isBuilding == value)
            {
                return;
            }

            _isBuilding = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanBuild));
            RefreshCommands();
        }
    }

    public double BuildProgress
    {
        get => _buildProgress;
        private set
        {
            if (Math.Abs(_buildProgress - value) < 0.01)
            {
                return;
            }

            _buildProgress = value;
            OnPropertyChanged();
        }
    }

    public string BuildStatus
    {
        get => _buildStatus;
        private set
        {
            if (_buildStatus == value)
            {
                return;
            }

            _buildStatus = value;
            OnPropertyChanged();
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set
        {
            if (_statusText == value)
            {
                return;
            }

            _statusText = value;
            OnPropertyChanged();
        }
    }

    public string? LastBuildPath
    {
        get => _lastBuildPath;
        private set
        {
            if (_lastBuildPath == value)
            {
                return;
            }

            _lastBuildPath = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasBuildResult));
            OpenBuildFolderCommand.RaiseCanExecuteChanged();
        }
    }

    public string? LastZipPath
    {
        get => _lastZipPath;
        private set
        {
            if (_lastZipPath == value)
            {
                return;
            }

            _lastZipPath = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasBuildResult));
            OpenBuildFolderCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasBuildResult => !string.IsNullOrWhiteSpace(LastBuildPath);
    public string BuildResultText => string.IsNullOrWhiteSpace(LastZipPath) ? "Carpeta lista" : "Carpeta + ZIP listos";

    public bool HasErrors
    {
        get => _hasErrors;
        private set
        {
            if (_hasErrors == value)
            {
                return;
            }

            _hasErrors = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanBuild));
            BuildCommand.RaiseCanExecuteChanged();
        }
    }

    public bool HasWarnings
    {
        get => _hasWarnings;
        private set
        {
            if (_hasWarnings == value)
            {
                return;
            }

            _hasWarnings = value;
            OnPropertyChanged();
        }
    }

    public bool HasIssues => Issues.Count > 0;
    public string ValidationSummary => HasErrors
        ? $"{CountText(Issues.Count(i => i.Severity == IssueSeverity.Error), "error", "errores")} por corregir"
        : HasWarnings
            ? CountText(Issues.Count(i => i.Severity == IssueSeverity.Warning), "aviso", "avisos")
            : "Sin problemas detectados";

    public bool CanBuild => !IsBuilding && Vehicles.Count > 0 && !HasErrors;

    public bool IsSpawnCodeEditable => !_project.MetaFiles.Any(f =>
        MetaCatalog.Classify(f.FileName) is MetaKind.Vehicles or MetaKind.CarVariations);

    public bool HasCustomVehiclesMeta => _project.MetaFiles.Any(f => MetaCatalog.Classify(f.FileName) == MetaKind.Vehicles);
    public bool HasCustomVariationsMeta => _project.MetaFiles.Any(f => MetaCatalog.Classify(f.FileName) == MetaKind.CarVariations);
    public bool HasCustomHandlingMeta => _project.MetaFiles.Any(f => MetaCatalog.Classify(f.FileName) == MetaKind.Handling);
    public bool HasCustomCarcolsMeta => _project.MetaFiles.Any(f => MetaCatalog.Classify(f.FileName) == MetaKind.CarCols);

    public string MetaSummary
    {
        get
        {
            var names = _project.MetaFiles
                .Select(f => f.FileName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            return names.Count == 0
                ? "Sin metas propios: se generarán plantillas."
                : "Metas propios: " + string.Join(", ", names);
        }
    }

    public string BuildResultPath => LastBuildPath ?? string.Empty;

    public void AddPaths(IEnumerable<string> paths)
    {
        if (IsBuilding)
        {
            return;
        }

        var scan = FileScanner.Scan(paths);
        if (scan.Accepted.Count == 0)
        {
            AddLog(LogLevel.Warning, "No se encontraron archivos compatibles.");
            StatusText = "No se agregó nada";
            return;
        }

        var before = _project.Vehicles.Count;
        ProjectSynchronizer.AddScannedFiles(_project, scan.Accepted);
        RebuildVehicles();
        MarkDirty();
        RefreshValidation();

        AddLog(LogLevel.Success, $"Agregados {CountText(scan.Accepted.Count, "archivo", "archivos")}.");
        if (scan.Ignored.Count > 0)
        {
            AddLog(LogLevel.Muted, $"Ignorados {CountText(scan.Ignored.Count, "archivo", "archivos")} no compatibles (readme, imágenes, etc.).");
        }

        if (scan.Missing.Count > 0)
        {
            AddLog(LogLevel.Warning, $"No se encontraron {CountText(scan.Missing.Count, "ruta", "rutas")}.");
        }

        var newVehicles = _project.Vehicles.Count - before;
        if (newVehicles > 0)
        {
            AddLog(LogLevel.Info, $"Detectados {CountText(newVehicles, "vehículo nuevo", "vehículos nuevos")}.");
        }

        StatusText = ProjectSubtitle;
    }

    public void RemoveFile(PackFile file)
    {
        if (IsBuilding)
        {
            return;
        }

        ProjectSynchronizer.RemoveFile(_project, file);
        RebuildVehicles();
        MarkDirty();
        RefreshValidation();
        AddLog(LogLevel.Muted, $"Quitado del proyecto: {file.FileName}");
        StatusText = ProjectSubtitle;
    }

    public void RemoveVehicle(VehicleViewModel vehicle)
    {
        if (IsBuilding)
        {
            return;
        }

        ProjectSynchronizer.RemoveVehicle(_project, vehicle.Entry);
        RebuildVehicles();
        MarkDirty();
        RefreshValidation();
        AddLog(LogLevel.Muted, $"Vehículo quitado: {vehicle.OriginalSpawnCode}");
        StatusText = ProjectSubtitle;
    }

    public void OnVehicleChanged(VehicleViewModel vehicle)
    {
        MarkDirty();
        OnPropertyChanged(nameof(SelectedVehicleTitle));
        RefreshValidation();
    }

    private void AddFiles()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Agregar archivos del vehículo",
            Multiselect = true,
            Filter = "Archivos de vehículo|*.yft;*.ytd;*.ydr;*.ybn;*.ydd;*.meta;*.awc;*.dat;*.rel|Todos los archivos|*.*"
        };

        if (dialog.ShowDialog() == true)
        {
            AddPaths(dialog.FileNames);
        }
    }

    private void AddFolder()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Agregar carpeta del vehículo"
        };

        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
        {
            AddPaths(new[] { dialog.FolderName });
        }
    }

    private void ClearProject()
    {
        if (ConfirmAction is not null
            && !ConfirmAction("Limpiar proyecto", "Se quitarán todos los vehículos y archivos del proyecto. Los archivos originales no se borran del disco."))
        {
            return;
        }

        _project.Vehicles.Clear();
        _project.ExtraFiles.Clear();
        _project.MetaFiles.Clear();
        RebuildVehicles();
        MarkDirty();
        RefreshValidation();
        AddLog(LogLevel.Muted, "Proyecto limpiado.");
        StatusText = "Proyecto limpiado";
    }

    private void NewProject()
    {
        if (IsDirty && _project.TotalFileCount > 0 && ConfirmAction is not null
            && !ConfirmAction("Nuevo proyecto", "Se perderán los cambios no guardados del proyecto actual. ¿Continuar?"))
        {
            return;
        }

        _project = new PackProject
        {
            ResourceName = "mi_pack_vehiculos",
            Author = string.IsNullOrWhiteSpace(_settings.Author) ? "Tu Nombre" : _settings.Author,
            Description = "Recurso vehicular generado con Durty Cars Tool"
        };
        _projectPath = null;
        IsDirty = false;
        RebuildVehicles();
        RefreshValidation();
        AddLog(LogLevel.Info, "Nuevo proyecto creado.");
        StatusText = "Nuevo proyecto";
    }

    private void SaveProject()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Guardar proyecto",
            Filter = "Proyecto Durty Cars|*.durtycars|JSON|*.json",
            DefaultExt = ".durtycars",
            AddExtension = true,
            FileName = string.IsNullOrWhiteSpace(ResourceName) ? "mi_pack" : ResourceName
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            ProjectStore.Save(_project, dialog.FileName);
            _projectPath = dialog.FileName;
            _settings.LastProjectPath = dialog.FileName;
            IsDirty = false;
            AddLog(LogLevel.Success, $"Proyecto guardado: {dialog.FileName}");
            StatusText = "Proyecto guardado";
        }
        catch (Exception ex)
        {
            ShowMessage("No se pudo guardar", ex.Message);
            AddLog(LogLevel.Error, "No se pudo guardar el proyecto: " + ex.Message);
        }
    }

    private void OpenProject()
    {
        if (IsDirty && _project.TotalFileCount > 0 && ConfirmAction is not null
            && !ConfirmAction("Abrir proyecto", "Se perderán los cambios no guardados del proyecto actual. ¿Continuar?"))
        {
            return;
        }

        var dialog = new OpenFileDialog
        {
            Title = "Abrir proyecto",
            Filter = "Proyecto Durty Cars|*.durtycars|JSON|*.json|Todos los archivos|*.*"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            _project = ProjectStore.Load(dialog.FileName);
            _projectPath = dialog.FileName;
            _settings.LastProjectPath = dialog.FileName;
            RebuildVehicles();
            RefreshValidation();
            IsDirty = false;
            AddLog(LogLevel.Success, $"Proyecto abierto: {dialog.FileName}");
            StatusText = "Proyecto abierto";
        }
        catch (Exception ex)
        {
            ShowMessage("No se pudo abrir", ex.Message);
            AddLog(LogLevel.Error, "No se pudo abrir el proyecto: " + ex.Message);
        }
    }

    private void BrowseOutput()
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Seleccionar carpeta de salida"
        };

        if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
        {
            OutputDirectory = dialog.FolderName;
        }
    }

    private async Task BuildAsync()
    {
        if (IsBuilding)
        {
            return;
        }

        RefreshValidation();
        if (HasErrors)
        {
            AddLog(LogLevel.Error, "Hay errores en el proyecto. Revisa la lista de validación.");
            StatusText = "Corrige los errores antes de construir";
            return;
        }

        var probeOptions = CreateBuildOptions(overwrite: false);
        var paths = ResourceBuilder.GetOutputPaths(_project, probeOptions);
        var exists = Directory.Exists(paths.ResourcePath)
            || (CreateZip && File.Exists(paths.ZipPath));

        if (exists && ConfirmAction is not null
            && !ConfirmAction("Reemplazar recurso",
                $"Ya existe:\n{paths.ResourcePath}\n\n¿Quieres reemplazarlo? Se borrará el contenido anterior de esa carpeta."))
        {
            AddLog(LogLevel.Muted, "Construcción cancelada.");
            return;
        }

        var options = CreateBuildOptions(overwrite: true);
        IsBuilding = true;
        BuildProgress = 0;
        BuildStatus = "Preparando archivos...";
        StatusText = "Construyendo recurso...";
        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        CancelBuildCommand.RaiseCanExecuteChanged();

        AddLog(LogLevel.Info, $"Construyendo '{ResourceName}'...");

        try
        {
            var progress = new Progress<BuildProgress>(p =>
            {
                BuildProgress = p.Percent;
                BuildStatus = p.Message;
            });

            var result = await Task.Run(
                () => _builder.Build(_project, options, progress, cancellation.Token),
                cancellation.Token);

            foreach (var line in result.Log)
            {
                AddLog(LogLevel.Muted, line);
            }

            if (cancellation.IsCancellationRequested)
            {
                BuildStatus = "Cancelado";
                StatusText = "Construcción cancelada";
                AddLog(LogLevel.Warning, "Construcción cancelada.");
            }
            else
            {
                foreach (var warning in result.Warnings)
                {
                    AddLog(LogLevel.Warning, warning);
                }

                if (result.Success)
                {
                    LastBuildPath = result.ResourcePath;
                    LastZipPath = result.ZipPath;
                    _settings.LastBuildPath = result.ResourcePath ?? string.Empty;
                    OnPropertyChanged(nameof(BuildResultPath));
                    OnPropertyChanged(nameof(BuildResultText));
                    BuildProgress = 100;
                    BuildStatus = "¡Recurso construido!";
                    StatusText = "Recurso construido correctamente";
                    AddLog(LogLevel.Success, "Recurso construido correctamente.");
                    AddLog(LogLevel.Info, "Copia la carpeta a resources/ y agrega ensure en server.cfg.");

                    if (OpenFolderAfterBuild && !string.IsNullOrWhiteSpace(result.ResourcePath))
                    {
                        OpenFolder(result.ResourcePath);
                    }
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        AddLog(LogLevel.Error, error);
                    }

                    BuildStatus = "Error al construir";
                    StatusText = "Error al construir";
                    AddLog(LogLevel.Error, "No se pudo construir el recurso.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            BuildStatus = "Cancelado";
            StatusText = "Construcción cancelada";
            AddLog(LogLevel.Warning, "Construcción cancelada.");
        }
        catch (Exception ex)
        {
            BuildStatus = "Error";
            StatusText = "Error al construir";
            AddLog(LogLevel.Error, "Error inesperado: " + ex.Message);
        }
        finally
        {
            IsBuilding = false;
            _cancellation?.Dispose();
            _cancellation = null;
            CancelBuildCommand.RaiseCanExecuteChanged();
        }
    }

    private void CancelBuild()
    {
        if (_cancellation is not null)
        {
            AddLog(LogLevel.Muted, "Cancelando construcción...");
            _cancellation.Cancel();
        }
    }

    private void OpenBuildFolder()
    {
        if (!string.IsNullOrWhiteSpace(LastBuildPath))
        {
            OpenFolder(LastBuildPath);
        }
    }

    private void OpenFolder(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            AddLog(LogLevel.Warning, "No se pudo abrir la carpeta: " + ex.Message);
        }
    }

    private BuildOptions CreateBuildOptions(bool overwrite) => new()
    {
        OutputDirectory = OutputDirectory,
        CreateZip = CreateZip,
        GenerateMissingMetas = GenerateMissingMetas,
        IncludeVehicleNames = IncludeVehicleNames,
        Overwrite = overwrite
    };

    private void RebuildVehicles()
    {
        var selectedCode = SelectedVehicle?.Entry.OriginalSpawnCode;
        Vehicles.Clear();

        foreach (var entry in _project.Vehicles)
        {
            Vehicles.Add(new VehicleViewModel(entry, this));
        }

        SelectedVehicle = Vehicles.FirstOrDefault(v =>
            string.Equals(v.OriginalSpawnCode, selectedCode, StringComparison.OrdinalIgnoreCase))
            ?? Vehicles.FirstOrDefault();

        RefreshPackFiles();
        NotifyCounts();
        RefreshSpawnEditable();
        ClearCommand.RaiseCanExecuteChanged();
    }

    private void RefreshPackFiles()
    {
        PackFiles.Clear();

        foreach (var meta in _project.MetaFiles
                     .OrderBy(f => MetaCatalog.LoadOrder(MetaCatalog.Classify(f.FileName)))
                     .ThenBy(f => f.FileName, StringComparer.OrdinalIgnoreCase))
        {
            PackFiles.Add(new PackFileViewModel(meta, false, RemoveFile));
        }

        foreach (var extra in _project.ExtraFiles.OrderBy(f => f.FileName, StringComparer.OrdinalIgnoreCase))
        {
            PackFiles.Add(new PackFileViewModel(extra, false, RemoveFile));
        }

        OnPropertyChanged(nameof(HasPackFiles));
    }

    private void NotifyCounts()
    {
        OnPropertyChanged(nameof(HasVehicles));
        OnPropertyChanged(nameof(VehicleCount));
        OnPropertyChanged(nameof(FileCount));
        OnPropertyChanged(nameof(MetaCount));
        OnPropertyChanged(nameof(ExtraCount));
        OnPropertyChanged(nameof(ProjectSubtitle));
        OnPropertyChanged(nameof(ProjectTitle));
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(OutputPathPreview));
        OnPropertyChanged(nameof(MetaSummary));
        OnPropertyChanged(nameof(HasCustomVehiclesMeta));
        OnPropertyChanged(nameof(HasCustomVariationsMeta));
        OnPropertyChanged(nameof(HasCustomHandlingMeta));
        OnPropertyChanged(nameof(HasCustomCarcolsMeta));
    }

    private void RefreshSpawnEditable()
    {
        OnPropertyChanged(nameof(IsSpawnCodeEditable));
        foreach (var vehicle in Vehicles)
        {
            vehicle.RefreshEditableState();
        }
    }

    private void RefreshValidation()
    {
        var options = CreateBuildOptions(overwrite: true);
        var validation = _builder.Validate(_project, options);

        Issues.Clear();
        foreach (var issue in validation.Issues
                     .OrderBy(i => i.Severity)
                     .ThenBy(i => i.Message, StringComparer.OrdinalIgnoreCase))
        {
            Issues.Add(issue);
        }

        HasErrors = validation.ErrorCount > 0;
        HasWarnings = validation.WarningCount > 0;
        OnPropertyChanged(nameof(HasIssues));
        OnPropertyChanged(nameof(ValidationSummary));
        OnPropertyChanged(nameof(CanBuild));
        BuildCommand.RaiseCanExecuteChanged();
        ClearCommand.RaiseCanExecuteChanged();
    }

    private void MarkDirty()
    {
        if (!IsBuilding)
        {
            IsDirty = true;
        }

        OnPropertyChanged(nameof(ProjectSubtitle));
        OnPropertyChanged(nameof(ProjectTitle));
        OnPropertyChanged(nameof(WindowTitle));
    }

    private void RefreshCommands()
    {
        AddFilesCommand.RaiseCanExecuteChanged();
        AddFolderCommand.RaiseCanExecuteChanged();
        ClearCommand.RaiseCanExecuteChanged();
        BuildCommand.RaiseCanExecuteChanged();
        BrowseOutputCommand.RaiseCanExecuteChanged();
        SaveProjectCommand.RaiseCanExecuteChanged();
        OpenProjectCommand.RaiseCanExecuteChanged();
        NewProjectCommand.RaiseCanExecuteChanged();
        OpenBuildFolderCommand.RaiseCanExecuteChanged();
        CancelBuildCommand.RaiseCanExecuteChanged();
    }

    private static string CountText(int count, string singular, string plural) =>
        $"{count} {(count == 1 ? singular : plural)}";

    private void ShowMessage(string title, string message)
    {
        if (MessageAction is not null)
        {
            MessageAction(title, message);
            return;
        }

        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void AddLog(LogLevel level, string message)
    {
        Logs.Add(new LogEntry(level, message));
        while (Logs.Count > 400)
        {
            Logs.RemoveAt(0);
        }
    }
}
