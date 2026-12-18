using System;
using System.Runtime.InteropServices;

using Microsoft.Win32.SafeHandles;

namespace HDDStopper.Models.Disks;

internal static class SeekPenaltyDetector
{
    private const uint IoctlStorageQueryProperty = 0x002D1400;
    private const uint StorageDeviceSeekPenaltyProperty = 7;
    private const uint PropertyStandardQuery = 0;
    private const uint FileShareReadWrite = 3;
    private const uint OpenExisting = 3;

    public static bool? IncursSeekPenalty(int diskNumber)
    {
        using var handle = CreateFile($@"\\.\PhysicalDrive{diskNumber}", 0, FileShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (handle.IsInvalid) return null;

        var query = new StoragePropertyQuery { PropertyId = StorageDeviceSeekPenaltyProperty, QueryType = PropertyStandardQuery };
        return DeviceIoControl(handle, IoctlStorageQueryProperty,
            ref query, Marshal.SizeOf<StoragePropertyQuery>(),
            out var result, Marshal.SizeOf<DeviceSeekPenaltyDescriptor>(),
            out _, IntPtr.Zero)
            ? result.IncursSeekPenalty != 0
            : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StoragePropertyQuery
    {
        public uint PropertyId;
        public uint QueryType;
        public byte AdditionalParameters;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceSeekPenaltyDescriptor
    {
        public uint Version;
        public uint Size;
        public byte IncursSeekPenalty;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint ioControlCode,
        ref StoragePropertyQuery inBuffer, int inBufferSize,
        out DeviceSeekPenaltyDescriptor outBuffer, int outBufferSize,
        out int bytesReturned, IntPtr overlapped);
}
