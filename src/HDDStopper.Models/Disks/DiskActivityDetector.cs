using System;
using System.Runtime.InteropServices;

using Microsoft.Win32.SafeHandles;

namespace HDDStopper.Models.Disks;

// IOCTL_DISK_PERFORMANCE отдаёт счётчики драйвера (диск не будит); ATA-команды мимо драйвера в них не попадают,
// поэтому наш опрос состояния (CHECK POWER MODE) активностью не считается.
internal static class DiskActivityDetector
{
    private const uint IoctlDiskPerformance = 0x00070020;
    private const uint FileShareReadWrite = 3;
    private const uint OpenExisting = 3;
    private const int BufferSize = 256;
    private const int ReadCountOffset = 40;
    private const int WriteCountOffset = 44;

    /// <summary>Число операций чтения и записи с момента старта драйвера; null — счётчики недоступны.</summary>
    public static ulong? GetOperationCount(int diskNumber)
    {
        using var handle = CreateFile($@"\\.\PhysicalDrive{diskNumber}", 0, FileShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (handle.IsInvalid) return null;

        var buffer = Marshal.AllocHGlobal(BufferSize);
        try
        {
            if (!DeviceIoControl(handle, IoctlDiskPerformance, IntPtr.Zero, 0, buffer, BufferSize, out _, IntPtr.Zero))
                return null;

            var reads = (uint)Marshal.ReadInt32(buffer, ReadCountOffset);
            var writes = (uint)Marshal.ReadInt32(buffer, WriteCountOffset);
            return (ulong)reads + writes;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint ioControlCode,
        IntPtr inBuffer, int inBufferSize,
        IntPtr outBuffer, int outBufferSize,
        out int bytesReturned, IntPtr overlapped);
}
