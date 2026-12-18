using System.Collections.Generic;

using CommunityToolkit.Mvvm.Messaging;

using HDDStopper.Models.Disks;
using HDDStopper.ViewModels.Disks;
using HDDStopper.ViewModels.Messages;
using HDDStopper.ViewModels.Models;

using Xunit;

namespace HDDStopper.Tests;

public class DisksViewModelTests
{
    private readonly StrongReferenceMessenger messenger = new();
    private readonly DisksViewModel vm;

    public DisksViewModelTests() => vm = new DisksViewModel(messenger);

    private static DiskItem Disk(int number, bool isSystem = false) =>
        new(new DiskInfo { Number = number, Name = "M", IsSystem = isSystem });

    [Fact]
    public void StopAll_CannotExecute_WhenEmpty() =>
        Assert.False(vm.StopAllDisksCommand.CanExecute(null));

    [Fact]
    public void StopAll_CanExecute_WhenDisksAdded()
    {
        vm.Items.Add(Disk(1));
        Assert.True(vm.StopAllDisksCommand.CanExecute(null));
    }

    [Fact]
    public void IsStoppingAny_FollowsItems()
    {
        var disk = Disk(1);
        vm.Items.Add(disk);

        disk.IsStopping = true;
        Assert.True(vm.IsStoppingAny);
        Assert.False(vm.StopAllDisksCommand.CanExecute(null));

        disk.IsStopping = false;
        Assert.False(vm.IsStoppingAny);
    }

    [Fact]
    public void StopDisk_SendsMessage_ForNonSystemDisk()
    {
        var disk = Disk(1);
        var received = new List<DiskItem>();
        messenger.Register<StopDiskMessage>(this, (_, m) => received.Add(m.Disk));

        vm.StopDiskCommand.Execute(disk);

        Assert.Equal([disk], received);
    }

    [Fact]
    public void StopDisk_System_WithoutAnswer_DoesNothing()
    {
        var received = new List<DiskItem>();
        messenger.Register<StopDiskMessage>(this, (_, m) => received.Add(m.Disk));

        vm.StopDiskCommand.Execute(Disk(0, isSystem: true));

        Assert.Empty(received);
    }

    [Fact]
    public void StopDisk_System_Confirmed_SendsMessage()
    {
        var received = new List<DiskItem>();
        messenger.Register<ConfirmRequestMessage>(this, (_, m) => m.Reply(true));
        messenger.Register<StopDiskMessage>(this, (_, m) => received.Add(m.Disk));

        vm.StopDiskCommand.Execute(Disk(0, isSystem: true));

        Assert.Single(received);
    }
}
