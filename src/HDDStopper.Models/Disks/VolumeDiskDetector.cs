using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using Microsoft.Win32.SafeHandles;

namespace HDDStopper.Models.Disks;

internal static class VolumeDiskDetector
{
    private const uint IoctlVolumeGetVolumeDiskExtents = 0x00560000;
    private const uint FileShareReadWrite = 3;
    private const uint OpenExisting = 3;
    private const int BufferSize = 1024;
    private const int ExtentsOffset = 8;
    private const int ExtentSize = 24;

    // Номера физических дисков, на которых лежит том (том может занимать несколько дисков)
    public static IReadOnlyList<int> GetDiskNumbers(char driveLetter)
    {
        using var handle = CreateFile($@"\\.\{char.ToUpperInvariant(driveLetter)}:", 0, FileShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (handle.IsInvalid) return [];

        var buffer = new byte[BufferSize];
        if (!DeviceIoControl(handle, IoctlVolumeGetVolumeDiskExtents, IntPtr.Zero, 0, buffer, buffer.Length, out _, IntPtr.Zero))
            return [];

        var count = (int)BitConverter.ToUInt32(buffer, 0);
        var result = new List<int>();
        for (var i = 0; i < count && ExtentsOffset + (i + 1) * ExtentSize <= buffer.Length; i++)
            result.Add((int)BitConverter.ToUInt32(buffer, ExtentsOffset + i * ExtentSize));
        return result;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint ioControlCode,
        IntPtr inBuffer, int inBufferSize,
        [Out] byte[] outBuffer, int outBufferSize,
        out int bytesReturned, IntPtr overlapped);
}
