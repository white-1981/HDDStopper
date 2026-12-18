using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.ViewModels.Messages;
using HDDStopper.ViewModels.Models;

namespace HDDStopper.ViewModels.Disks;

public partial class DisksViewModel : ObservableObject
{
    private readonly IMessenger messenger;

    public DisksViewModel(IMessenger messenger)
    {
        this.messenger = messenger;

        Items.CollectionChanged += OnItemsChanged;
    }

    public ObservableCollection<DiskItem> Items { get; } = [];

    [ObservableProperty] public partial bool IsStoppingAny { get; set; }

    private void OnItemsChanged(object sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
            foreach (DiskItem disk in e.NewItems)
                disk.PropertyChanged += OnItemPropertyChanged;
        if (e.OldItems is not null)
            foreach (DiskItem disk in e.OldItems)
                disk.PropertyChanged -= OnItemPropertyChanged;
        StopAllDisksCommand.NotifyCanExecuteChanged();
    }

    private void OnItemPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(DiskItem.IsStopping)) return;
        IsStoppingAny = Items.Any(x => x.IsStopping);
        StopAllDisksCommand.NotifyCanExecuteChanged();
    }

    // Остановка диска с Windows или pagefile может подвесить систему — спрашиваем явно (нет ответа = нет)
    private bool ConfirmSystemDisks(IReadOnlyCollection<DiskItem> disks)
    {
        var system = disks.Where(x => x.Info.IsSystem).ToList();
        if (system.Count == 0) return true;

        var names = string.Join("\n", system.Select(x => x.Title));
        var request = messenger.Send(new ConfirmRequestMessage(
            $"Остановка системного диска может подвесить Windows:\n\n{names}\n\nВсё равно остановить?"));
        return request.HasReceivedResponse && request.Response;
    }

    [RelayCommand]
    private void StopDisk(DiskItem disk)
    {
        if (ConfirmSystemDisks([disk]))
            messenger.Send(new StopDiskMessage(disk));
    }

    private bool CanStopAllDisks() => Items.Count > 0 && Items.All(x => !x.IsStopping);

    [RelayCommand(CanExecute = nameof(CanStopAllDisks))]
    private void StopAllDisks()
    {
        var disks = Items.ToList();
        if (!ConfirmSystemDisks(disks)) return;

        foreach (var disk in disks)
            messenger.Send(new StopDiskMessage(disk));
    }
}
