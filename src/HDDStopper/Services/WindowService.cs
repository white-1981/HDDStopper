using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.Models.Configuration;
using HDDStopper.Models.Constants;
using HDDStopper.ViewModels.Messages;
using HDDStopper.ViewModels.Windows;
using HDDStopper.Views.Windows;

namespace HDDStopper.Services;

public class WindowService(
    IMessenger messenger,
    Config config,
    ConfigService configService,
    MainWindowViewModel mainWindowViewModel,
    MainWindow mainWindow) : IRecipient<ConfirmRequestMessage>, IRecipient<StartInTrayChangedMessage>, IDisposable
{
    private const int GwlStyle = -16;
    private const int WsMinimizeBox = 0x20000;
    private const int WsMaximizeBox = 0x10000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int value);

    private bool _isExiting;

    public void Receive(StartInTrayChangedMessage message) => config.IsStartInTray = message.IsEnabled;

    // Окно может быть скрыто (трей) — тогда окно-владелец у диалога не нужно
    public void Receive(ConfirmRequestMessage message) => message.Reply(
        (mainWindow.IsVisible
            ? MessageBox.Show(mainWindow, message.Text, AppConstants.Name,
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
            : MessageBox.Show(message.Text, AppConstants.Name,
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)) == MessageBoxResult.Yes);

    public void Dispose() => messenger.UnregisterAll(this);

    /// <summary>Показывает окно из трея.</summary>
    public void Show()
    {
        mainWindow.Show();
        if (mainWindow.WindowState == WindowState.Minimized)
            SystemCommands.RestoreWindow(mainWindow);
        mainWindow.Activate();
    }

    /// <summary>Полный выход: закрытие окна иначе сворачивает его в трей.</summary>
    public void Exit()
    {
        _isExiting = true;
        Application.Current.Shutdown();
    }

    internal void Start()
    {
        // Значение ставим до подписки, чтобы не получить собственное сообщение
        mainWindowViewModel.Automation.IsStartInTrayEnabled = config.IsStartInTray;
        messenger.RegisterAll(this);

        var bounds = new Rect(config.Left, config.Top, config.Width, config.Height);
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);

        if (!config.FromFile || !screen.IntersectsWith(bounds))
            mainWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        mainWindow.Left = config.Left;
        mainWindow.Top = config.Top;
        mainWindow.Width = config.Width;
        mainWindow.Height = config.Height;
        mainWindow.DataContext = mainWindowViewModel;
        mainWindow.SourceInitialized += OnSourceInitialized;
        mainWindow.Closing += OnClosing;
        mainWindow.StateChanged += OnStateChanged;
        Application.Current.SessionEnding += (_, _) => _isExiting = true;

        // В трей стартуем по настройке или с аргументом (так запускает автозапуск)
        if (!config.IsStartInTray && !Environment.GetCommandLineArgs().Contains(AppConstants.TrayArgument))
            mainWindow.Show();
    }

    // Скрыть только «развернуть» нельзя: Windows показывает кнопки сворачивания и разворачивания парой.
    // Закрытие и так прячет окно в трей, поэтому убираем обе — остаётся только «закрыть»
    private void OnSourceInitialized(object sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(mainWindow).Handle;
        SetWindowLong(handle, GwlStyle, GetWindowLong(handle, GwlStyle) & ~(WsMinimizeBox | WsMaximizeBox));
    }

    // Окно не масштабируется и не максимизируется, поэтому свёрнутое — это просто «спрятать в трей»
    private void OnStateChanged(object sender, EventArgs e)
    {
        if (mainWindow.WindowState != WindowState.Minimized) return;

        // Состояние не трогаем: у скрытого окна смена состояния не доходит до системы, и оно показывалось бы свёрнутым.
        // Восстанавливает его Show()
        mainWindow.Hide();
    }

    private void OnClosing(object sender, CancelEventArgs e)
    {
        if (_isExiting)
        {
            mainWindow.Closing -= OnClosing;
            mainWindow.StateChanged -= OnStateChanged;
        }
        else
        {
            e.Cancel = true;
            mainWindow.Hide();
        }

        config.Left = mainWindow.Left;
        config.Top = mainWindow.Top;
        config.Width = mainWindow.Width;
        config.Height = mainWindow.Height;

        // Окно ушло в трей — сохраняем настройки (прозрачность и т.п.), не дожидаясь выхода
        if (!_isExiting) configService.Save();
    }
}
