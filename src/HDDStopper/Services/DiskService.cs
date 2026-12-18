using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.Models.Constants;
using HDDStopper.Models.Disks;
using HDDStopper.ViewModels.Automation;
using HDDStopper.ViewModels.Messages;
using HDDStopper.ViewModels.Models;
using HDDStopper.ViewModels.Windows;

using Microsoft.Extensions.Logging;

namespace HDDStopper.Services;

public class DiskService(
    ILogger<DiskService> logger,
    IMessenger messenger,
    DiskProvider diskProvider,
    MainWindowViewModel mainWindowViewModel,
    AutomationViewModel automationViewModel) : IRecipient<StopDiskMessage>, IDisposable
{
    private readonly CancellationTokenSource cts = new();
    private readonly Dictionary<int, (ulong? Count, DateTime Since)> lastActivity = [];

    public void Receive(StopDiskMessage message) => _ = StopSafeAsync(message.Disk);

    // WMI и DeviceIoControl выполняются в пуле: окно не ждёт список дисков
    internal void Start()
    {
        messenger.RegisterAll(this);
        _ = LoadAndRefreshAsync(cts.Token);
    }

    public void Dispose()
    {
        messenger.UnregisterAll(this);
        cts.Cancel();
    }

    private async Task LoadAndRefreshAsync(CancellationToken token)
    {
        try
        {
            var watch = Stopwatch.StartNew();
            var disks = await Task.Run(diskProvider.GetHddList, token);
            logger.LogDebug("Список HDD получен за {Ms} мс", watch.ElapsedMilliseconds);

            foreach (var disk in disks)
                mainWindowViewModel.Disks.Items.Add(new DiskItem(disk));
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось получить список HDD");
            return;
        }

        if (mainWindowViewModel.Disks.Items.Count > 0)
            await RefreshDisksLoopAsync(token);
    }

    private async Task StopSafeAsync(DiskItem disk)
    {
        try
        {
            await StopAsync(disk);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Остановка диска {Disk}: непредвиденная ошибка", disk.Title);
        }
    }

    private async Task RefreshDisksLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                var items = mainWindowViewModel.Disks.Items.ToList();
                var samples = await Task.Run(() => items
                    .Select(x => (State: diskProvider.GetSpinState(x.Info.Number), Activity: diskProvider.GetActivityCount(x.Info.Number)))
                    .ToList(),
                    token);
                for (var i = 0; i < items.Count; i++)
                {
                    items[i].State = samples[i].State;
                    AutoStopIfIdle(items[i], samples[i].Activity);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Не удалось обновить состояние дисков");
            }

            try { await Task.Delay(AppConstants.DiskRefreshInterval, token); }
            catch (OperationCanceledException) { return; }
        }
    }

    // Диск простаивает, пока счётчик операций не меняется; системные диски автоматически не останавливаем
    // (остановка требует подтверждения пользователя, а без него может подвесить систему)
    private void AutoStopIfIdle(DiskItem disk, ulong? activity)
    {
        var number = disk.Info.Number;
        var now = DateTime.UtcNow;

        var changed = activity is null
            || !lastActivity.TryGetValue(number, out var last)
            || last.Count != activity;
        if (changed || disk.State != SpinState.Spinning)
            lastActivity[number] = (activity, now);

        if (!changed
            && disk.State == SpinState.Spinning
            && !disk.IsStopping
            && !disk.Info.IsSystem
            && automationViewModel.IsAutoStopEnabled
            && now - lastActivity[number].Since >= TimeSpan.FromSeconds(automationViewModel.IdleSeconds))
        {
            logger.LogInformation("Диск {Disk} не используется {Seconds} с: останавливаем автоматически", disk.Title, automationViewModel.IdleSeconds);
            _ = StopSafeAsync(disk);
        }
    }

    private async Task StopAsync(DiskItem disk)
    {
        if (disk.IsStopping) return;

        disk.IsStopping = true;
        try
        {
            logger.LogInformation("Остановка диска {Disk}: начало", disk.Title);
            var stopped = await Task.Run(() =>
            {
                try
                {
                    return diskProvider.Stop(disk.Info.Number);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Не удалось остановить диск {Disk}", disk.Info.Number);
                    return false;
                }
            });

            if (stopped)
            {
                disk.State = SpinState.Stopped;
                logger.LogInformation("Остановка диска {Disk}: завершена", disk.Title);
            }
            else
            {
                logger.LogWarning("Не удалось остановить диск {Disk}: нужны права администратора и ATA-диск", disk.Info.Number);
                logger.LogInformation("Остановка диска {Disk}: завершена с ошибкой", disk.Title);
            }
        }
        finally
        {
            disk.IsStopping = false;
        }
    }
}
