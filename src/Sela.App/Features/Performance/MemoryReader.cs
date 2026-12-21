using System.Runtime.InteropServices;

namespace Sela.App.Features.Performance;

internal sealed class MemoryReader(Func<(ulong Total, ulong Available)?> readCapacity)
{
    internal MemoryReader() : this(ReadPhysicalMemory)
    {
    }

    internal MemoryReading Read()
    {
        return readCapacity() is { Total: > 0 } capacity && capacity.Available <= capacity.Total
            ? MemoryReading.FromCapacity(capacity.Total, capacity.Available)
            : MemoryReading.WithoutValue(MetricStatus.Failed);
    }

    private static (ulong Total, ulong Available)? ReadPhysicalMemory()
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref status) ? (status.TotalPhysical, status.AvailablePhysical) : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
}
