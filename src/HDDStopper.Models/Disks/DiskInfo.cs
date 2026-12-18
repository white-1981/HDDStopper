using System;
using System.Collections.Generic;

namespace HDDStopper.Models.Disks;

public class DiskInfo
{
    public int Number { get; set; }
    public string Name { get; set; }
    public ulong SizeBytes { get; set; }
    public bool IsSystem { get; set; }
    public IReadOnlyList<string> DriveLetters { get; set; } = Array.Empty<string>();
}
