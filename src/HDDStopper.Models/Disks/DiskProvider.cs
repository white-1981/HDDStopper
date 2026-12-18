using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;

using Microsoft.Extensions.Logging;

namespace HDDStopper.Models.Disks;

public class DiskProvider(ILogger<DiskProvider> logger)
{
    private const ushort MediaTypeUnspecified = 0;
    private const ushort MediaTypeHdd = 3;
    private const ushort BusTypeScsi = 1;
    private const ushort BusTypeAta = 3;
    private const ushort BusTypeRaid = 8;
    private const ushort BusTypeSas = 10;
    private const ushort BusTypeSata = 11;

    public IReadOnlyList<DiskInfo> GetHddList()
    {
        var systemDisks = GetSystemDiskNumbers();
        var driveLetters = GetDriveLetters();
        var scope = new ManagementScope(@"root\Microsoft\Windows\Storage");
        using var searcher = new ManagementObjectSearcher(scope,
            new ObjectQuery("SELECT DeviceId, FriendlyName, Size, MediaType, BusType FROM MSFT_PhysicalDisk"));
        using var disks = searcher.Get();

        return disks.Cast<ManagementObject>()
            .Select(x =>
            {
                using (x)
                {
                    var number = int.Parse(Convert.ToString(x["DeviceId"]));
                    return IsHdd(number, Convert.ToUInt16(x["MediaType"]), Convert.ToUInt16(x["BusType"]))
                        ? new DiskInfo
                        {
                            Number = number,
                            Name = Convert.ToString(x["FriendlyName"])?.Trim(),
                            SizeBytes = Convert.ToUInt64(x["Size"]),
                            IsSystem = systemDisks.Contains(number),
                            DriveLetters = driveLetters.TryGetValue(number, out var letters) ? letters : [],
                        }
                        : null;
                }
            })
            .Where(x => x is not null)
            .OrderBy(x => x.Number)
            .ToList();
    }

    public SpinState GetSpinState(int number) => PowerModeDetector.IsStandby(number) switch
    {
        true => SpinState.Stopped,
        false => SpinState.Spinning,
        null => SpinState.Unknown,
    };

    public ulong? GetActivityCount(int number) => DiskActivityDetector.GetOperationCount(number);

    public bool Stop(int number)
    {
        logger.LogDebug("PhysicalDrive{Number}: отправляем ATA STANDBY IMMEDIATE", number);
        var stopped = PowerModeDetector.Standby(number);
        logger.LogDebug("PhysicalDrive{Number}: команда {Result}", number, stopped ? "принята" : "отклонена");
        return stopped;
    }

    // Буквы томов по номерам физических дисков
    private Dictionary<int, List<string>> GetDriveLetters()
    {
        var result = new Dictionary<int, List<string>>();
        try
        {
            foreach (var drive in DriveInfo.GetDrives().Where(x => x.DriveType == DriveType.Fixed))
            {
                var letter = drive.Name.Substring(0, 2);
                foreach (var number in VolumeDiskDetector.GetDiskNumbers(letter[0]))
                {
                    if (!result.TryGetValue(number, out var letters))
                        result[number] = letters = [];
                    letters.Add(letter);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось определить буквы томов");
        }

        return result;
    }

    // Диски с Windows и файлом подкачки: их остановка может подвесить систему
    private HashSet<int> GetSystemDiskNumbers()
    {
        var letters = new HashSet<char>();
        try
        {
            var root = Path.GetPathRoot(Environment.SystemDirectory);
            if (!string.IsNullOrEmpty(root)) letters.Add(root[0]);

            using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_PageFileUsage");
            using var pageFiles = searcher.Get();
            foreach (var pageFile in pageFiles.Cast<ManagementObject>())
                using (pageFile)
                {
                    var name = Convert.ToString(pageFile["Name"]);
                    if (!string.IsNullOrEmpty(name)) letters.Add(name[0]);
                }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось определить системные диски");
        }

        var numbers = new HashSet<int>();
        foreach (var letter in letters)
            foreach (var number in VolumeDiskDetector.GetDiskNumbers(letter))
                numbers.Add(number);
        logger.LogDebug("Системные диски: {Numbers}", string.Join(", ", numbers));
        return numbers;
    }

    // MediaType бывает Unspecified даже у обычных HDD: тогда берём только внутренние шины (ATA/SATA/SAS/SCSI/RAID)
    // и решает seek penalty; если драйвер его не отдаёт — считаем HDD. USB-флешки, SD, виртуальные диски и NVMe исключены.
    private static bool IsHdd(int number, ushort mediaType, ushort busType) =>
        mediaType == MediaTypeHdd
        || mediaType == MediaTypeUnspecified
        && busType is BusTypeAta or BusTypeScsi or BusTypeRaid or BusTypeSas or BusTypeSata
        && (SeekPenaltyDetector.IncursSeekPenalty(number) ?? true);
}
