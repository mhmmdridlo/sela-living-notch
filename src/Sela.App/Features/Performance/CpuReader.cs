using System.Runtime.InteropServices;

namespace Sela.App.Features.Performance;

internal sealed class CpuReader
{
    private const ushort AllProcessorGroups = ushort.MaxValue;
    private readonly Func<CpuTimes?>? readTimes;
    private CpuTimes? baseline;

    internal CpuReader()
    {
        // GetSystemTimes reports only the caller's primary group above 64 logical processors.
        if (GetActiveProcessorCount(AllProcessorGroups) is > 0 and <= 64)
        {
            readTimes = ReadSystemTimes;
        }
    }

    internal CpuReader(Func<CpuTimes?> readTimes)
    {
        this.readTimes = readTimes;
    }

    // The sampler owns this reader and calls it sequentially.
    internal MetricReading Read()
    {
        if (readTimes is null)
        {
            return MetricReading.WithoutValue(MetricStatus.Unavailable);
        }

        var prior = baseline;
        baseline = readTimes();
        if (baseline is not { } current)
        {
            return MetricReading.WithoutValue(MetricStatus.Failed);
        }

        if (prior is not { } previous)
        {
            return MetricReading.WithoutValue(MetricStatus.WarmingUp);
        }

        if (current.Kernel < previous.Kernel || current.User < previous.User || current.Idle < previous.Idle)
        {
            ResetBaseline();
            return MetricReading.WithoutValue(MetricStatus.Failed);
        }

        var kernel = current.Kernel - previous.Kernel;
        var user = current.User - previous.User;
        var idle = current.Idle - previous.Idle;
        var total = (UInt128)kernel + user;
        if (total == 0 || idle > kernel)
        {
            ResetBaseline();
            return MetricReading.WithoutValue(MetricStatus.Failed);
        }

        return MetricReading.FromPercent((double)(total - idle) / (double)total * 100);
    }

    // Call on the sampler thread before the first read after resume.
    internal void ResetBaseline() => baseline = null;

    private static CpuTimes? ReadSystemTimes() =>
        GetSystemTimes(out var idle, out var kernel, out var user)
            ? new CpuTimes(idle.Ticks, kernel.Ticks, user.Ticks)
            : null;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileTime
    {
        public uint Low;
        public uint High;

        public readonly ulong Ticks => ((ulong)High << 32) | Low;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out FileTime idle, out FileTime kernel, out FileTime user);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetActiveProcessorCount(ushort groupNumber);
}

internal readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User);
