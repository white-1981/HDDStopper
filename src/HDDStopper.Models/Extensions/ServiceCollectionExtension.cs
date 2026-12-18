using Microsoft.Extensions.DependencyInjection;

using HDDStopper.Models.Configuration;
using HDDStopper.Models.Disks;

namespace HDDStopper.Models.Extensions;

public static class ServiceCollectionExtension
{
    public static IServiceCollection AddModels(this IServiceCollection services) => services

        .AddSingleton<DiskProvider>()
        .AddSingleton<ConfigProvider>()
        .AddSingleton<Config>();
}
