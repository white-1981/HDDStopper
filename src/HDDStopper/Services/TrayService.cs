using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Threading;

using Microsoft.Extensions.Logging;

using HDDStopper.Models.Constants;
using HDDStopper.Models.Disks;
using HDDStopper.ViewModels.Models;
using HDDStopper.ViewModels.Windows;

namespace HDDStopper.Services;

public class TrayService(
    ILogger<TrayService> logger,
    WindowService windowService,
    MainWindowViewModel mainWindowViewModel) : IDisposable
{
    private const int LoadingFrameCount = 8;
    private static readonly TimeSpan LoadingFrameInterval = TimeSpan.FromMilliseconds(120);

    private enum TrayState { Idle, Noise, Loading }

    private NotifyIcon _notifyIcon;
    private Icon _idleIcon;
    private Icon _noiseIcon;
    private Icon[] _loadingIcons;
    private DispatcherTimer _loadingTimer;
    private DispatcherTimer _clickTimer;
    private int _loadingFrame;
    private TrayState? _state;

    public void Start()
    {
        var menu = new ContextMenuStrip
        {
            Renderer = new TrayMenuRenderer(),
            ShowImageMargin = false,
            Font = SystemFonts.MenuFont,
        };
        menu.Items.Add("Открыть", null, (_, _) => windowService.Show());
        menu.Items.Add("Остановить все", null, (_, _) => StopAll());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => windowService.Exit());
        foreach (ToolStripItem item in menu.Items)
            item.Padding = new Padding(0, 4, 0, 4);
        menu.Padding = new Padding(0, 3, 0, 3);
        menu.Opening += (_, _) => TrayMenuRenderer.ApplyRoundedRegion(menu);
        menu.Resize += (_, _) => TrayMenuRenderer.ApplyRoundedRegion(menu);

        _idleIcon = LoadIcon("idle");
        _noiseIcon = LoadIcon("noise");
        _loadingIcons = Enumerable.Range(0, LoadingFrameCount).Select(i => LoadIcon($"loading-{i}")).ToArray();

        _notifyIcon = new NotifyIcon
        {
            Icon = _idleIcon,
            Text = AppConstants.Name,
            ContextMenuStrip = menu,
            Visible = true,
        };


        // Одиночный клик — остановить все, двойной — показать окно: ждём, не придёт ли второй клик
        _clickTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(SystemInformation.DoubleClickTime) };
        _clickTimer.Tick += (_, _) =>
        {
            _clickTimer.Stop();
            StopAll();
        };
        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) _clickTimer.Start();
        };
        _notifyIcon.DoubleClick += (_, _) =>
        {
            _clickTimer.Stop();
            windowService.Show();
        };

        _loadingTimer = new DispatcherTimer { Interval = LoadingFrameInterval };
        _loadingTimer.Tick += (_, _) => NextLoadingFrame();

        // Список дисков загружается асинхронно, состояние меняется в UI-потоке
        var items = mainWindowViewModel.Disks.Items;
        items.CollectionChanged += OnItemsChanged;
        foreach (var disk in items)
            disk.PropertyChanged += OnDiskPropertyChanged;
        UpdateState();

        logger.LogDebug("Иконка в трее создана");
    }

    public void Dispose()
    {
        if (_notifyIcon is null) return;

        var items = mainWindowViewModel.Disks.Items;
        items.CollectionChanged -= OnItemsChanged;
        foreach (var disk in items)
            disk.PropertyChanged -= OnDiskPropertyChanged;

        _loadingTimer.Stop();
        _loadingTimer = null;
        _clickTimer.Stop();
        _clickTimer = null;

        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();

        _idleIcon?.Dispose();
        _noiseIcon?.Dispose();
        foreach (var icon in _loadingIcons)
            icon?.Dispose();

        _notifyIcon = null;

        logger.LogDebug("Иконка в трее удалена");
    }

    // Иконки лежат в WPF-ресурсах exe (Resources/Tray), размер — под трей
    private static Icon LoadIcon(string name)
    {
        var uri = new Uri($"pack://application:,,,/Resources/Tray/{name}.ico");
        using var stream = System.Windows.Application.GetResourceStream(uri)!.Stream;
        return new Icon(stream, SystemInformation.SmallIconSize);
    }

    private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
            foreach (DiskItem disk in e.NewItems)
                disk.PropertyChanged += OnDiskPropertyChanged;
        if (e.OldItems is not null)
            foreach (DiskItem disk in e.OldItems)
                disk.PropertyChanged -= OnDiskPropertyChanged;
        UpdateState();
    }

    private void OnDiskPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(DiskItem.State) or nameof(DiskItem.IsStopping))
            UpdateState();
    }

    // Остановка приоритетнее: пока она идёт — крутится спиннер, иначе шум, если вращается хоть один диск
    private void UpdateState()
    {
        var disks = mainWindowViewModel.Disks.Items;
        var state = disks.Any(x => x.IsStopping) ? TrayState.Loading
            : disks.Any(x => x.State == SpinState.Spinning) ? TrayState.Noise
            : TrayState.Idle;
        if (state == _state) return;

        _state = state;
        switch (state)
        {
            case TrayState.Loading:
                _loadingFrame = 0;
                _notifyIcon.Icon = _loadingIcons[0];
                _loadingTimer.Start();
                break;
            case TrayState.Noise:
                _loadingTimer.Stop();
                _notifyIcon.Icon = _noiseIcon;
                break;
            default:
                _loadingTimer.Stop();
                _notifyIcon.Icon = _idleIcon;
                break;
        }
    }

    private void NextLoadingFrame()
    {
        _loadingFrame = (_loadingFrame + 1) % LoadingFrameCount;
        _notifyIcon.Icon = _loadingIcons[_loadingFrame];
    }

    private void StopAll()
    {
        var command = mainWindowViewModel.Disks.StopAllDisksCommand;
        if (command.CanExecute(null))
            command.Execute(null);
    }
}
