namespace Sela.App.Features.Performance;

internal sealed record PerformanceSnapshot(
    DateTimeOffset SampledAt,
    MetricReading Cpu,
    MetricReading Gpu,
    MemoryReading Ram,
    ulong? GpuAdapterLuid = null);

internal enum MetricStatus
{
    Unavailable,
    WarmingUp,
    Failed,
    Available
}

internal readonly record struct MetricReading
{
    private MetricReading(MetricStatus status, double? percent)
    {
        Status = status;
        Percent = percent;
    }

    internal MetricStatus Status { get; }
    internal double? Percent { get; }

    internal static MetricReading FromPercent(double percent)
    {
        if (!double.IsFinite(percent) || percent is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(percent));
        }

        return new MetricReading(MetricStatus.Available, percent);
    }

    internal static MetricReading WithoutValue(MetricStatus status) => status switch
    {
        MetricStatus.Unavailable or MetricStatus.WarmingUp or MetricStatus.Failed => new(status, null),
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };
}

internal readonly record struct MemoryReading
{
    private MemoryReading(MetricReading utilization, ulong? usedBytes, ulong? totalBytes)
    {
        Utilization = utilization;
        UsedBytes = usedBytes;
        TotalBytes = totalBytes;
    }

    internal MetricReading Utilization { get; }
    internal ulong? UsedBytes { get; }
    internal ulong? TotalBytes { get; }
    internal double? UsedGiB => UsedBytes / (double)(1UL << 30);
    internal double? TotalGiB => TotalBytes / (double)(1UL << 30);

    internal static MemoryReading FromCapacity(ulong totalBytes, ulong availableBytes)
    {
        if (totalBytes == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalBytes));
        }

        if (availableBytes > totalBytes)
        {
            throw new ArgumentOutOfRangeException(nameof(availableBytes));
        }

        var usedBytes = totalBytes - availableBytes;
        var percent = (double)usedBytes / totalBytes * 100;
        return new MemoryReading(MetricReading.FromPercent(percent), usedBytes, totalBytes);
    }

    internal static MemoryReading WithoutValue(MetricStatus status) =>
        new(MetricReading.WithoutValue(status), null, null);
}
