using System;
using System.Windows;
using System.Windows.Media;

using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.Models.Configuration;
using HDDStopper.ViewModels.Messages;
using HDDStopper.ViewModels.Windows;
using HDDStopper.Views.Windows;

namespace HDDStopper.Services;

public class ThemeService(
    IMessenger messenger,
    Config config,
    MainWindowViewModel mainWindowViewModel,
    MainWindow mainWindow) : IRecipient<ThemeChangedMessage>, IRecipient<PanelOpacityChangedMessage>, IDisposable
{
    private const string LightUri = "pack://application:,,,/HDDStopper.Views;component/Themes/Light.xaml";
    private const string DarkUri = "pack://application:,,,/HDDStopper.Views;component/Themes/Dark.xaml";

    private ResourceDictionary current;

    public void Receive(ThemeChangedMessage message)
    {
        config.IsDarkTheme = message.IsDark;
        Apply(message.IsDark);
    }

    public void Receive(PanelOpacityChangedMessage message)
    {
        config.PanelOpacity = message.Percent;
        ApplyPanelOpacity();
    }

    public void Dispose() => messenger.UnregisterAll(this);

    internal void Start()
    {
        // Значение ставим до подписки, чтобы не получить собственное сообщение
        mainWindowViewModel.IsDarkTheme = config.IsDarkTheme;
        mainWindowViewModel.PanelOpacity = config.PanelOpacity;
        Apply(config.IsDarkTheme);

        messenger.RegisterAll(this);
    }

    private void Apply(bool isDark)
    {
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        if (current is not null) dictionaries.Remove(current);

        current = new ResourceDictionary { Source = new Uri(isDark ? DarkUri : LightUri) };
        dictionaries.Add(current);

        ApplyPanelOpacity();
        WindowBackdrop.Apply(mainWindow, isDark);
    }

    /// <summary>Подменяет альфа-канал полупрозрачных кистей панелей (в словаре темы лежат базовые значения).</summary>
    private void ApplyPanelOpacity()
    {
        SetAlpha("Theme.Surface", config.PanelOpacity / 100.0);
        SetAlpha("Theme.Header", config.PanelOpacity / 100.0 * 0.85);
    }

    private void SetAlpha(string key, double alpha)
    {
        var color = ((SolidColorBrush)current[key]).Color;
        color.A = (byte)Math.Round(255 * alpha);
        current[key] = new SolidColorBrush(color);
    }
}
