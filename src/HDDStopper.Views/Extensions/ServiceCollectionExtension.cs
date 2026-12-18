using Microsoft.Extensions.DependencyInjection;

using HDDStopper.Views.Windows;

namespace HDDStopper.Views.Extensions;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddViews(this IServiceCollection services) => services

        .AddSingleton<MainWindow>();
}
