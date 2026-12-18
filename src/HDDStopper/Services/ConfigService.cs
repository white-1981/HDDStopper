using System;
using System.Windows;

using HDDStopper.Models.Configuration;
using HDDStopper.Models.Constants;

using Microsoft.Extensions.Logging;

namespace HDDStopper.Services;

public class ConfigService(
    ILogger<ConfigService> logger,
    ConfigProvider configProvider,
    Config config) : IDisposable
{
    public void Start()
    {
        try
        {
            configProvider.Load(AppConstants.ConfigPath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка при загрузке конфигурации: {e:l}", ex.Message);
        }

        if (!config.FromFile) config.IsDarkTheme = ThemeDetector.IsSystemDark();

        if (config.Width <= 0) config.Width = AppConstants.WindowWidth;
        if (config.Height <= 0) config.Height = AppConstants.WindowHeight;

        if (!config.FromFile && config.Height > SystemParameters.WorkArea.Height)
        {
            var height = SystemParameters.WorkArea.Height - AppConstants.WindowMargin * 2;
            var ratio = config.Width / config.Height;
            config.Width = height * ratio;
            config.Height = height;
            config.Left = (SystemParameters.WorkArea.Width - config.Width) / 2;
            config.Top = AppConstants.WindowMargin;
        }

        logger.LogDebug("Загружена конфигурация: {@c:l}", config);
    }

    public void Dispose() => Save();

    /// <summary>Пишет конфиг на диск; приложение живёт в трее, поэтому сохраняем не только при выходе.</summary>
    public void Save()
    {
        try
        {
            configProvider.Save(AppConstants.ConfigPath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка при сохранение конфигурации: {e:l}", ex.Message);
        }
    }
}
