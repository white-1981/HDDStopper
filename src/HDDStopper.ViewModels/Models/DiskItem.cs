using CommunityToolkit.Mvvm.ComponentModel;

using HDDStopper.Models.Disks;

namespace HDDStopper.ViewModels.Models;

public partial class DiskItem(DiskInfo info) : ObservableObject
{
    private const ulong GigaByte = 1024UL * 1024 * 1024;
    private const ulong TeraByte = 1024 * GigaByte;

    public DiskInfo Info { get; } = info;

    public string Title
    {
        get
        {
            var title = $"Диск {Info.Number}";
            if (Info.DriveLetters.Count > 0) title += $" ({string.Join(", ", Info.DriveLetters)})";
            return Info.IsSystem ? $"{title} — системный" : title;
        }
    }

    public string Model => Info.Name;

    public string SizeText => Info.SizeBytes >= TeraByte
        ? $"{(double)Info.SizeBytes / TeraByte:0.#} ТБ"
        : $"{Info.SizeBytes / GigaByte} ГБ";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial SpinState State { get; set; }

    [ObservableProperty] public partial bool IsStopping { get; set; }

    public string StatusText => State switch
    {
        SpinState.Spinning => "Вращается",
        SpinState.Stopped => "Остановлен",
        _ => "Неизвестно",
    };
}
