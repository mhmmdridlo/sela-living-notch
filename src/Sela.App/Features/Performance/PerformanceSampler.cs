using System.Diagnostics;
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

        var sampledAt = DateTimeOffset.UtcNow;
        var preference = Volatile.Read(ref preferredGpuId);
        if (lastAdapterRefresh == 0 ||
            !string.Equals(preference, lastPreferredGpuId, StringComparison.OrdinalIgnoreCase) ||
            Stopwatch.GetElapsedTime(lastAdapterRefresh) >= AdapterRefreshInterval)
        {
            adapter = GpuAdapterDiscovery.SelectAdapter(GpuAdapterDiscovery.Enumerate(), preference);
            lastPreferredGpuId = preference;
            lastAdapterRefresh = Stopwatch.GetTimestamp();
        }

        var snapshot = new PerformanceSnapshot(
            sampledAt,
            cpu.Read(),
            adapter is not null ? gpu.Read(adapter.Luid) : MetricReading.WithoutValue(MetricStatus.Unavailable),
            ram.Read(),
            adapter?.Luid);

        if (Volatile.Read(ref resumePending) == 0)
        {
            Volatile.Write(ref latest, new PerformanceFrame(snapshot, Array.AsReadOnly(history.Add(snapshot))));
        }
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
