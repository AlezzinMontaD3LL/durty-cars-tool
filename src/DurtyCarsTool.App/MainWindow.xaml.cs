using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DurtyCarsTool.App.Services;
using DurtyCarsTool.App.ViewModels;
using DurtyCarsTool.App.Views;

namespace DurtyCarsTool.App;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly MainViewModel _viewModel;

    public MainWindow(AppSettings settings)
    {
        _settings = settings;
        _viewModel = new MainViewModel(settings);

        InitializeComponent();

        DataContext = _viewModel;
        _viewModel.ConfirmAction = (title, message) => ConfirmDialog.Ask(this, title, message);
        _viewModel.MessageAction = (title, message) =>
            ConfirmDialog.Ask(this, title, message, "Entendido", string.Empty, showCancel: false);

        _viewModel.Logs.CollectionChanged += Logs_CollectionChanged;
    }

    public MainViewModel ViewModel => _viewModel;

    public bool SkipClosePrompt { get; set; }

    public bool SkipSettingsSave { get; set; }

    public void LoadDemoProject()
    {
        try
        {
            var demoDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DurtyCarsTool",
                "demo");

            if (Directory.Exists(demoDirectory))
            {
                Directory.Delete(demoDirectory, true);
            }

            Directory.CreateDirectory(demoDirectory);

            CreateDummy(Path.Combine(demoDirectory, "adder.yft"), 2_450_000);
            CreateDummy(Path.Combine(demoDirectory, "adder_hi.yft"), 1_180_000);
            CreateDummy(Path.Combine(demoDirectory, "adder.ytd"), 6_240_000);
            CreateDummy(Path.Combine(demoDirectory, "adder_mods.ydr"), 780_000);
            CreateDummy(Path.Combine(demoDirectory, "adder_interior.ydr"), 310_000);

            CreateDummy(Path.Combine(demoDirectory, "police.yft"), 1_890_000);
            CreateDummy(Path.Combine(demoDirectory, "police_hi.yft"), 940_000);
            CreateDummy(Path.Combine(demoDirectory, "police.ytd"), 4_120_000);
            CreateDummy(Path.Combine(demoDirectory, "police_signs.ytd"), 260_000);

            File.WriteAllText(Path.Combine(demoDirectory, "handling.meta"), """
                <?xml version="1.0" encoding="UTF-8"?>
                <CHandlingDataMgr>
                  <HandlingData>
                    <Item type="CHandlingData">
                      <handlingName>ADDER</handlingName>
                    </Item>
                    <Item type="CHandlingData">
                      <handlingName>POLICE</handlingName>
                    </Item>
                  </HandlingData>
                </CHandlingDataMgr>
                """);

            _viewModel.AddPaths(new[] { demoDirectory });
            _viewModel.ResourceName = "durty_demo_pack";
            _viewModel.Author = "AlezzinMontana.DLL";
            _viewModel.Description = "Pack de demostración de Durty Cars Tool";

            var adder = _viewModel.Vehicles.FirstOrDefault(v =>
                string.Equals(v.SpawnCode, "adder", StringComparison.OrdinalIgnoreCase));
            if (adder is not null)
            {
                adder.DisplayName = "Adder";
                adder.Make = "Truffade";
                adder.VehicleClass = "VC_SUPER";
            }

            var police = _viewModel.Vehicles.FirstOrDefault(v =>
                string.Equals(v.SpawnCode, "police", StringComparison.OrdinalIgnoreCase));
            if (police is not null)
            {
                police.DisplayName = "Police Cruiser";
                police.Make = "Vapid";
                police.VehicleClass = "VC_EMERGENCY";
            }

            _viewModel.SelectedVehicle = adder ?? _viewModel.Vehicles.FirstOrDefault();
        }
        catch
        {
            // Demo data is only used for screenshots and visual checks.
        }
    }

    public void CaptureScreenshot(string path)
    {
        RootLayout.UpdateLayout();

        var dpi = VisualTreeHelper.GetDpi(this);
        var scaleX = dpi.DpiScaleX <= 0 ? 1 : dpi.DpiScaleX;
        var scaleY = dpi.DpiScaleY <= 0 ? 1 : dpi.DpiScaleY;
        var width = Math.Max(1, (int)Math.Ceiling(RootLayout.ActualWidth * scaleX));
        var height = Math.Max(1, (int)Math.Ceiling(RootLayout.ActualHeight * scaleY));

        var bitmap = new RenderTargetBitmap(width, height, 96 * scaleX, 96 * scaleY, PixelFormats.Pbgra32);
        bitmap.Render(RootLayout);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    private static void CreateDummy(string path, int size)
    {
        using var stream = File.Create(path);
        stream.SetLength(size);
    }



    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (_settings.WindowWidth >= MinWidth && _settings.WindowHeight >= MinHeight)
        {
            Width = _settings.WindowWidth;
            Height = _settings.WindowHeight;
        }

        if (_settings.WindowLeft is { } left && _settings.WindowTop is { } top && IsOnScreen(left, top))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = left;
            Top = top;
        }

        if (_settings.WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Maximized;
        }

        UpdateMaximizeIcon();
        ScrollLogToEnd();
    }

    private static bool IsOnScreen(double left, double top)
    {
        return left >= SystemParameters.VirtualScreenLeft - 20
            && top >= SystemParameters.VirtualScreenTop - 20
            && left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 80
            && top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 80;
    }

    private void Window_Closing(object sender, CancelEventArgs e)
    {
        if (SkipClosePrompt)
        {
            SaveWindowSettings();
            return;
        }

        if (_viewModel.IsBuilding)
        {
            var close = ConfirmDialog.Ask(
                this,
                "Construcción en curso",
                "Se está construyendo el recurso. Si cierras ahora, la construcción se cancelará. ¿Quieres salir de todos modos?",
                "Cerrar de todas formas",
                "Seguir aquí");

            if (!close)
            {
                e.Cancel = true;
                return;
            }

            _viewModel.CancelBuildCommand.Execute(null);
        }

        if (_viewModel.IsDirty && _viewModel.FileCount > 0)
        {
            var close = ConfirmDialog.Ask(
                this,
                "Cambios sin guardar",
                "El proyecto tiene cambios que no se han guardado. ¿Quieres salir sin guardar?",
                "Salir sin guardar",
                "Cancelar");

            if (!close)
            {
                e.Cancel = true;
                return;
            }
        }

        SaveWindowSettings();
    }

    private void SaveWindowSettings()
    {
        if (SkipSettingsSave)
        {
            return;
        }

        var bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, ActualWidth, ActualHeight)
            : RestoreBounds;

        if (bounds.Width >= MinWidth && bounds.Height >= MinHeight)
        {
            _settings.WindowWidth = bounds.Width;
            _settings.WindowHeight = bounds.Height;
            _settings.WindowLeft = bounds.Left;
            _settings.WindowTop = bounds.Top;
        }

        _settings.WindowState = WindowState == WindowState.Minimized
            ? WindowState.Normal
            : WindowState;

        _settings.Save();
    }

    private void Window_StateChanged(object sender, EventArgs e)
    {
        UpdateMaximizeIcon();
    }

    private void UpdateMaximizeIcon()
    {
        if (MaximizeIcon is null)
        {
            return;
        }

        var maximized = WindowState == WindowState.Maximized;
        MaximizeIcon.Data = (Geometry?)TryFindResource(maximized ? "IconRestore" : "IconMaximize");
        MaximizeButton.ToolTip = maximized ? "Restaurar" : "Maximizar";
    }

    private void Window_SourceInitialized(object sender, EventArgs e)
    {
        // The custom chrome is fully drawn in WPF; nothing to configure on the native frame.
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        if (e.ButtonState == MouseButtonState.Pressed && WindowState == WindowState.Normal)
        {
            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // DragMove can throw if the mouse button is released mid-call.
            }
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Maximize_Click(object sender, RoutedEventArgs e)
    {
        ToggleMaximize();
    }

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        if (_viewModel.IsBuilding || !e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.None;
            DropOverlay.Visibility = Visibility.Collapsed;
        }
        else
        {
            e.Effects = DragDropEffects.Copy;
            DropOverlay.Visibility = Visibility.Visible;
        }

        e.Handled = true;
    }

    private void Window_DragLeave(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        DropOverlay.Visibility = Visibility.Collapsed;

        if (_viewModel.IsBuilding || !e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            _viewModel.AddPaths(paths);
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);

        if (ctrl && e.Key == Key.N)
        {
            _viewModel.NewProjectCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (ctrl && e.Key == Key.O)
        {
            _viewModel.OpenProjectCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (ctrl && e.Key == Key.S)
        {
            _viewModel.SaveProjectCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.F5)
        {
            if (_viewModel.BuildCommand.CanExecute(null))
            {
                _viewModel.BuildCommand.Execute(null);
            }

            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && _viewModel.IsBuilding)
        {
            _viewModel.CancelBuildCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void Logs_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            ScrollLogToEnd();
        }
    }

    private void ScrollLogToEnd()
    {
        Dispatcher.BeginInvoke(() =>
        {
            if (LogList.Items.Count > 0)
            {
                LogList.ScrollIntoView(LogList.Items[^1]);
            }
        }, DispatcherPriority.Background);
    }
}
