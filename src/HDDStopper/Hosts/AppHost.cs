using HDDStopper.Services;

using Microsoft.Extensions.Logging;

namespace HDDStopper.Hosts;

public class AppHost(
    ILogger<AppHost> logger,
    ConfigService configService,
    ThemeService themeService,
    WindowService windowService,
    TrayService trayService,
    AutostartService autostartService,
    AutoStopService autoStopService,
    DiskService diskService)
{
    public void Start()
    {
        logger.LogInformation("Приложение запускается...");

        configService.Start();
        autoStopService.Start();
        diskService.Start();
        themeService.Start();
        autostartService.Start();
        windowService.Start();
        trayService.Start();

        logger.LogInformation("Приложение запушено");
    }

    public void Stop()
    {
        logger.LogInformation("Приложение останавливается...");

        trayService.Dispose();
        autostartService.Dispose();
        autoStopService.Dispose();
        windowService.Dispose();
        themeService.Dispose();
        diskService.Dispose();
        configService.Dispose();

        logger.LogInformation("Приложение остановлено\n");
    }
}
