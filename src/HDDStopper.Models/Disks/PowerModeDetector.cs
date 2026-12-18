using System;
using System.Runtime.InteropServices;

using Microsoft.Win32.SafeHandles;

namespace HDDStopper.Models.Disks;

// ATA CHECK POWER MODE (E5h) не выводит диск из режима ожидания; STANDBY IMMEDIATE (E0h) останавливает шпиндель.
// Нужны права на запись в PhysicalDrive (администратор) и ATA-совместимый диск, иначе результат null.
internal static class PowerModeDetector
{
    private const uint IoctlAtaPassThrough = 0x0004D02C;
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareReadWrite = 3;
    private const uint OpenExisting = 3;
    private const ushort AtaFlagsDrdyRequired = 0x01;
    private const byte CommandCheckPowerMode = 0xE5;
    private const byte CommandStandbyImmediate = 0xE0;
    private const byte StatusError = 0x01;
    private const byte PowerModeStandby = 0x00;

    public static bool? IsStandby(int diskNumber) =>
        Execute(diskNumber, CommandCheckPowerMode) is { } file ? file[1] == PowerModeStandby : null;

    public static bool Standby(int diskNumber) => Execute(diskNumber, CommandStandbyImmediate) is not null;

    private static byte[] Execute(int diskNumber, byte command)
    {
        using var handle = CreateFile($@"\\.\PhysicalDrive{diskNumber}", GenericRead | GenericWrite, FileShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (handle.IsInvalid) return null;

        var size = Marshal.SizeOf<AtaPassThroughEx>();
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            var request = new AtaPassThroughEx
            {
                Length = (ushort)size,
                AtaFlags = AtaFlagsDrdyRequired,
                TimeOutValue = 5,
                PreviousTaskFile = new byte[8],
                CurrentTaskFile = new byte[8],
            };
            request.CurrentTaskFile[6] = command;
            Marshal.StructureToPtr(request, buffer, false);

            if (!DeviceIoControl(handle, IoctlAtaPassThrough, buffer, size, buffer, size, out _, IntPtr.Zero))
                return null;

            var result = Marshal.PtrToStructure<AtaPassThroughEx>(buffer);
            if ((result.CurrentTaskFile[6] & StatusError) != 0) return null;
            return result.CurrentTaskFile;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AtaPassThroughEx
    {
        public ushort Length;
        public ushort AtaFlags;
        public byte PathId;
        public byte TargetId;
        public byte Lun;
        public byte ReservedAsUchar;
        public uint DataTransferLength;
        public uint TimeOutValue;
        public uint ReservedAsUlong;
        public UIntPtr DataBufferOffset;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public byte[] PreviousTaskFile;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)] public byte[] CurrentTaskFile;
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
