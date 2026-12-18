using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.ViewModels.Messages;
using HDDStopper.ViewModels.Models;

namespace HDDStopper.ViewModels.Automation;

public partial class AutomationViewModel(IMessenger messenger) : ObservableObject
{
    // Начальные значения выставляет AutoStopService.Start() до подписки на сообщения
    [ObservableProperty] public partial bool IsAutoStopEnabled { get; set; } = true;
    [ObservableProperty] public partial int IdleSeconds { get; set; } = 1800;

    // Начальное значение выставляет AutostartService.Start() до подписки на сообщения
    [ObservableProperty] public partial bool IsAutostartEnabled { get; set; }

    // Начальное значение выставляет WindowService.Start() до подписки на сообщения
    [ObservableProperty] public partial bool IsStartInTrayEnabled { get; set; }

    public IdleOption[] IdleOptions { get; } =
    [
        new(1, "1 сек"),
        new(5, "5 сек"),
        new(10, "10 сек"),
        new(30, "30 сек"),
        new(60, "1 мин"),
        new(300, "5 мин"),
        new(600, "10 мин"),
        new(900, "15 мин"),
        new(1800, "30 мин"),
        new(3600, "1 час"),
        new(7200, "2 часа"),
    ];

    partial void OnIsAutoStopEnabledChanged(bool value) => messenger.Send(new AutoStopSettingsChangedMessage(value, IdleSeconds));

    partial void OnIdleSecondsChanged(int value) => messenger.Send(new AutoStopSettingsChangedMessage(IsAutoStopEnabled, value));

    partial void OnIsAutostartEnabledChanged(bool value) => messenger.Send(new AutostartChangedMessage(value));

    partial void OnIsStartInTrayEnabledChanged(bool value) => messenger.Send(new StartInTrayChangedMessage(value));
}
