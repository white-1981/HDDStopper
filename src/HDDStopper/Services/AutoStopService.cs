using System;
using System.Linq;

using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.Models.Configuration;
using HDDStopper.ViewModels.Automation;
using HDDStopper.ViewModels.Messages;

namespace HDDStopper.Services;

/// <summary>Переносит настройки автоостановки между <see cref="AutomationViewModel"/> и <see cref="Config"/>; сам диски не трогает — это делает <see cref="DiskService"/>.</summary>
public class AutoStopService(
    IMessenger messenger,
    Config config,
    AutomationViewModel automationViewModel) : IRecipient<AutoStopSettingsChangedMessage>, IDisposable
{
    public void Receive(AutoStopSettingsChangedMessage message)
    {
        config.IsAutoStop = message.IsEnabled;
        config.IdleSeconds = message.IdleSeconds;
    }

    public void Dispose() => messenger.UnregisterAll(this);

    internal void Start()
    {
        // Значения ставим до подписки, чтобы не получить собственные сообщения
        automationViewModel.IsAutoStopEnabled = config.IsAutoStop;
        automationViewModel.IdleSeconds = automationViewModel.IdleOptions.Any(x => x.Seconds == config.IdleSeconds)
            ? config.IdleSeconds
            : automationViewModel.IdleSeconds;
        messenger.RegisterAll(this);
    }
}
