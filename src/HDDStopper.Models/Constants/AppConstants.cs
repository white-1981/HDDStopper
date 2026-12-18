using System;
using System.IO;

namespace HDDStopper.Models.Constants;

public static class AppConstants
{
    public const string Name = "HDDStopper";

    /// <summary>Аргумент запуска: окно не показывать, остаться в трее (так стартует автозапуск).</summary>
    public const string TrayArgument = "--tray";

    /// <summary>Имя именованного мьютекса: второй экземпляр приложения не запускается.</summary>
    public const string MutexName = $"Global\\{Name}";

    public static readonly string AppPath = AppDomain.CurrentDomain.BaseDirectory;

    public static readonly string ConfigPath = Path.Combine(AppPath, $"{Name}.xml");


    public static readonly string LogPath = Path.Combine(AppPath, $"logs/{Name}-.log");
    public const string LogTemplate = "{Timestamp:dd-MM-yyyy HH:mm:ss.fff} [{Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}";

    public const double WindowMargin = 10;
    public const double WindowWidth = 700;
    public const double WindowHeight = 750;

    public const int DiskRefreshInterval = 5000;
}
