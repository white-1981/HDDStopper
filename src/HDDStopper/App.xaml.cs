using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.Hosts;
using HDDStopper.Logger;
using HDDStopper.Models.Configuration;
using HDDStopper.Models.Constants;
using HDDStopper.Models.Disks;
using HDDStopper.Services;
using HDDStopper.ViewModels.Automation;
using HDDStopper.ViewModels.Disks;
using HDDStopper.ViewModels.Windows;
using HDDStopper.Views.Windows;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Serilog;
using Serilog.Events;

namespace HDDStopper;

public partial class App
{
    private ServiceProvider _services;
    private AppHost _host;
    private Mutex _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, AppConstants.MutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            _mutex.Dispose();
            _mutex = null;
            Shutdown();
            return;
        }

        var messenger = WeakReferenceMessenger.Default;
        Log.Logger = new LoggerConfiguration()
           .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
           .MinimumLevel.Debug()
           .Enrich.FromLogContext()
           .Enrich.With<ShortClassNameEnricher>()
           .WriteTo.File(
               AppConstants.LogPath,
               rollingInterval: RollingInterval.Day,
               outputTemplate: AppConstants.LogTemplate)
           .CreateLogger();

        AppDomain.CurrentDomain.UnhandledException += OnAppDomain_CurrentDomain_UnhandledException;
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += OnTaskScheduler_UnobservedTaskException;

        _services = new ServiceCollection()
            .AddSingleton<IMessenger>(messenger)

            .AddLogging(b => b.ClearProviders().AddSerilog(dispose: true))

            .AddSingleton<DiskProvider>()
            .AddSingleton<ConfigProvider>()
            .AddSingleton<Config>()

            .AddSingleton<AutomationViewModel>()
            .AddSingleton<DisksViewModel>()
            .AddSingleton<MainWindowViewModel>()

            .AddSingleton<MainWindow>()

            .AddSingleton<ConfigService>()
            .AddSingleton<ThemeService>()
            .AddSingleton<WindowService>()
            .AddSingleton<TrayService>()
            .AddSingleton<AutostartService>()
            .AddSingleton<AutoStopService>()
            .AddSingleton<DiskService>()

            .AddSingleton<AppHost>()

            .BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateOnBuild = true,
                ValidateScopes = true,
            });

        _host = _services.GetRequiredService<AppHost>();
        _host.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Stop();

        _services?.Dispose();

        if (_mutex != null)
        {
            _mutex.ReleaseMutex();
            _mutex.Dispose();
        }

        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Необработанное исключение в UI-потоке: {e:l}", e.Exception.Message);
        MessageBox.Show(
            $"Необработанное исключение в UI-потоке:\n\n{e.Exception.Message}\n\n{e.Exception}",
            AppConstants.Name,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void OnAppDomain_CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is not Exception ex) return;

        if (e.IsTerminating)
        {
            Log.Fatal(ex, "Необработанное исключение в потоке: {e:l}", ex.Message);
            MessageBox.Show(
                $"Необработанное исключение в потоке:\n\n{ex.Message}\n\n{ex}",
                AppConstants.Name,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        else
            Log.Error(ex, "Необработанное исключение в потоке: {e:l}", ex.Message);
    }

    private static void OnTaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Необработанное исключение в задаче: {e:l}", e.Exception.Message);
        e.SetObserved();
    }
}
