using System.Reflection;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.Models.Constants;
using HDDStopper.ViewModels.Automation;
using HDDStopper.ViewModels.Disks;
using HDDStopper.ViewModels.Messages;

namespace HDDStopper.ViewModels.Windows;

public partial class MainWindowViewModel(
    IMessenger messenger,
    DisksViewModel disks,
    AutomationViewModel automation) : ObservableObject
{
    // Начальное значение выставляет ThemeService.Start() до подписки на сообщения
    [ObservableProperty] public partial bool IsDarkTheme { get; set; }

    // Начальное значение выставляет ThemeService.Start() до подписки на сообщения
    [ObservableProperty] public partial int PanelOpacity { get; set; }

    [ObservableProperty] public partial string Title { get; set; } = AppConstants.Name;
    [ObservableProperty] public partial string Version { get; set; } = Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3);

    public DisksViewModel Disks { get; } = disks;
    public AutomationViewModel Automation { get; } = automation;

    [RelayCommand]
    private void ToggleTheme() => IsDarkTheme = !IsDarkTheme;

    partial void OnIsDarkThemeChanged(bool value) => messenger.Send(new ThemeChangedMessage(value));
    partial void OnPanelOpacityChanged(int value) => messenger.Send(new PanelOpacityChangedMessage(value));
}
