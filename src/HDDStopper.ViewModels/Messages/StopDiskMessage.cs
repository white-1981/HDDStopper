using HDDStopper.ViewModels.Models;

namespace HDDStopper.ViewModels.Messages;

public class StopDiskMessage(DiskItem disk)
{
    public DiskItem Disk { get; } = disk;
}
