using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Sela.App.Platform;

namespace Sela.App.Features.Performance;

internal sealed record PerformanceFrame(PerformanceSnapshot Latest, IReadOnlyList<PerformanceSnapshot> History);

internal sealed class PerformanceSampler : IDisposable
{
    private static readonly TimeSpan SampleInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan AdapterRefreshInterval = TimeSpan.FromSeconds(5);

    private readonly CpuReader cpu = new();
    private readonly GpuReader gpu = new();
    private readonly MemoryReader ram = new();
    private readonly PerformanceHistory history = new();

    private PerformanceFrame? latest;
    private string? preferredGpuId;
    private string? lastPreferredGpuId;
    private GpuAdapterChoice? adapter;
    private long lastAdapterRefresh;
    private int resumePending;
    private int started;

    internal PerformanceSampler(string? preferredGpuId)
    {
        this.preferredGpuId = preferredGpuId;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    internal PerformanceFrame? Latest => Volatile.Read(ref latest);

    internal void UpdateGpuPreference(string? id) => Volatile.Write(ref preferredGpuId, id);

    internal async Task RunAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref started, 1) != 0)
        {
            throw new InvalidOperationException("The performance sampler already has a worker.");
        }

        using var timer = new PeriodicTimer(SampleInterval);
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            Sample();
        }
        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false));
    }

    private void Sample()
    {
        if (Interlocked.Exchange(ref resumePending, 0) != 0)
        {
            cpu.ResetBaseline();
            gpu.ResetBaseline();
            lastAdapterRefresh = 0;
        }

        var snapshot = Capture(DateTimeOffset.UtcNow, cpu.Read, ReadGpu, ram.Read, () => adapter?.Luid);

        if (Volatile.Read(ref resumePending) == 0)
        {
            Volatile.Write(ref latest, new PerformanceFrame(snapshot, Array.AsReadOnly(history.Add(snapshot))));
        }
    }

    internal static PerformanceSnapshot Capture(
        DateTimeOffset sampledAt,
        Func<MetricReading> readCpu,
        Func<MetricReading> readGpu,
        Func<MemoryReading> readMemory,
        Func<ulong?> gpuAdapterLuid)
    {
        var failed = MetricReading.WithoutValue(MetricStatus.Failed);
        return new PerformanceSnapshot(
            sampledAt,
            ReadMetric("CPU", readCpu, failed),
            ReadMetric("GPU", readGpu, failed),
            ReadMetric("RAM", readMemory, MemoryReading.WithoutValue(MetricStatus.Failed)),
            gpuAdapterLuid());
    }

    private static T ReadMetric<T>(string name, Func<T> read, T failed)
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is ExternalException or IOException or UnauthorizedAccessException
            or InvalidOperationException or ArgumentException or ArithmeticException
            or DllNotFoundException or EntryPointNotFoundException)
        {
            Trace.TraceWarning("Sela {0} sample failed: {1}", name, error.Message);
            return failed;
        }
    }

    private MetricReading ReadGpu()
    {

        var preference = Volatile.Read(ref preferredGpuId);
        if (lastAdapterRefresh == 0 ||
            !string.Equals(preference, lastPreferredGpuId, StringComparison.OrdinalIgnoreCase) ||
            Stopwatch.GetElapsedTime(lastAdapterRefresh) >= AdapterRefreshInterval)
        {
            adapter = GpuAdapterDiscovery.SelectAdapter(GpuAdapterDiscovery.Enumerate(), preference);
            lastPreferredGpuId = preference;
            lastAdapterRefresh = Stopwatch.GetTimestamp();
        }

        return adapter is { } active
            ? gpu.Read(active.Luid)
            : MetricReading.WithoutValue(MetricStatus.Unavailable);
    }

    private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            Interlocked.Exchange(ref resumePending, 1);
        }
    }

    public void Dispose()
    {
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        gpu.Dispose();
    }
}
