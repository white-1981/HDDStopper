using Microsoft.Extensions.DependencyInjection;

using HDDStopper.ViewModels.Automation;
using HDDStopper.ViewModels.Disks;
using HDDStopper.ViewModels.Windows;

namespace HDDStopper.ViewModels.Extensions;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddViewModels(this IServiceCollection services) => services

        .AddSingleton<AutomationViewModel>()
        .AddSingleton<DisksViewModel>()
        .AddSingleton<MainWindowViewModel>();
}
