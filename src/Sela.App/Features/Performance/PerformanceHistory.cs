namespace Sela.App.Features.Performance;

internal sealed class PerformanceHistory
{
    private static readonly TimeSpan HistoryWindow = TimeSpan.FromSeconds(60);
    private const int MaximumSamples = 60;
    private readonly List<PerformanceSnapshot> samples = new(MaximumSamples);
    private ulong? gpuAdapterLuid;

    // The sampler owns the history; publish the returned copy to other threads.
    internal PerformanceSnapshot[] Add(PerformanceSnapshot sample)
    {
        if (sample.GpuAdapterLuid != gpuAdapterLuid)
        {
            gpuAdapterLuid = sample.GpuAdapterLuid;
            for (var i = 0; i < samples.Count; i++)
            {
                samples[i] = samples[i] with
                {
                    Gpu = MetricReading.WithoutValue(MetricStatus.Unavailable),
                    GpuAdapterLuid = null
                };
            }
        }

        samples.RemoveAll(previous => sample.SampledAt - previous.SampledAt >= HistoryWindow);
        if (samples.Count == MaximumSamples)
        {
            samples.RemoveAt(0);
        }

        samples.Add(sample);
        return [.. samples];
    }
}
