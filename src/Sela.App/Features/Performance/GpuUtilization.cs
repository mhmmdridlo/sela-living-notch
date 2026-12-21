namespace Sela.App.Features.Performance;

internal readonly record struct GpuEngineSample(string InstanceName, double? Percent);

internal static class GpuUtilization
{
    internal static MetricReading ReadBusiestEngine(ulong adapterLuid, IEnumerable<GpuEngineSample> samples)
    {
        var matched = false;
        var totals = new Dictionary<(uint PhysicalAdapter, uint Engine), double>();

        foreach (var sample in samples)
        {
            if (!GpuEngineInstanceMatcher.TryMatch(sample.InstanceName, adapterLuid, out var instance))
            {
                continue;
            }

            matched = true;
            if (sample.Percent is not double percent || !double.IsFinite(percent) || percent is < 0 or > 100)
            {
                continue;
            }

            var key = (instance.PhysicalAdapterIndex, instance.EngineIndex);
            totals[key] = Math.Min(100, totals.GetValueOrDefault(key) + percent);
        }

        return totals.Count > 0
            ? MetricReading.FromPercent(totals.Values.Max())
            : MetricReading.WithoutValue(matched ? MetricStatus.Failed : MetricStatus.Unavailable);
    }
}
