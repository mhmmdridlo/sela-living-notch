using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Sela.App.Features.Performance;

internal sealed class GpuReader : IDisposable
{
    private const string GpuCounterPath = @"\GPU Engine(*)\Utilization Percentage";
    private const uint NoInstance = 0x800007D1;
    private const uint MoreData = 0x800007D2;
    private const uint NoData = 0x800007D5;
    private const uint FormatDouble = 0x200;

    private readonly string counterPath;
    private PdhQuery? query;
    private nint counter;
    private bool hasBaseline;
    private bool disposed;

    internal GpuReader() : this(GpuCounterPath)
    {
    }

    internal GpuReader(string counterPath)
    {
        this.counterPath = counterPath;
    }

    // The sampler owns this reader and calls it sequentially.
    internal MetricReading Read(ulong adapterLuid)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        if (!EnsureQuery())
        {
            return MetricReading.WithoutValue(MetricStatus.Unavailable);
        }

        var status = PdhCollectQueryData(query!);
        if (status != 0)
        {
            CloseQuery();
            return ReadFailure(status);
        }

        if (!hasBaseline)
        {
            hasBaseline = true;
            return MetricReading.WithoutValue(MetricStatus.WarmingUp);
        }

        var samples = ReadSamples(out status);
        return samples is null
            ? ReadFailure(status)
            : GpuUtilization.ReadBusiestEngine(adapterLuid, samples);
    }

    private bool EnsureQuery()
    {
        if (query is not null)
        {
            return true;
        }

        var status = PdhOpenQuery(null, 0, out var candidate);
        if (status != 0)
        {
            candidate?.Dispose();
            return false;
        }

        if (PdhAddEnglishCounter(candidate, counterPath, 0, out counter) != 0)
        {
            candidate.Dispose();
            return false;
        }

        query = candidate;
        return true;
    }

    private List<GpuEngineSample>? ReadSamples(out uint status)
    {
        // A wildcard counter supplies the current instance set after each collection.
        // Repeat the size probe if instances change while preparing the buffer.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            uint size = 0;
            status = PdhGetFormattedCounterArray(counter, FormatDouble, ref size, out _, 0);
            if (status != MoreData)
            {
                return status == 0 && size == 0 ? [] : null;
            }

            var buffer = Marshal.AllocHGlobal(checked((int)size));
            try
            {
                status = PdhGetFormattedCounterArray(counter, FormatDouble, ref size, out var count, buffer);
                if (status == MoreData)
                {
                    continue;
                }

                if (status != 0)
                {
                    return null;
                }

                var results = new List<GpuEngineSample>(checked((int)count));
                var itemSize = Marshal.SizeOf<CounterArrayItem>();
                for (var i = 0; i < count; i++)
                {
                    var item = Marshal.PtrToStructure<CounterArrayItem>(buffer + i * itemSize);
                    if (Marshal.PtrToStringUni(item.Name) is { } name)
                    {
                        results.Add(new GpuEngineSample(name, item.Status is 0 or 1 ? item.Value : null));
                    }
                }

                return results;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        status = MoreData;
        return null;
    }

    private static MetricReading ReadFailure(uint status) => MetricReading.WithoutValue(
        status is NoInstance or NoData ? MetricStatus.Unavailable : MetricStatus.Failed);

    internal void ResetBaseline() => CloseQuery();

    private void CloseQuery()
    {
        query?.Dispose();
        query = null;
        counter = 0;
        hasBaseline = false;
    }

    public void Dispose()
    {
        disposed = true;
        CloseQuery();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterArrayItem
    {
        public nint Name;
        public uint Status;
        public double Value;
    }

    private sealed class PdhQuery : SafeHandleZeroOrMinusOneIsInvalid
    {
        public PdhQuery() : base(ownsHandle: true)
        {
        }

        protected override bool ReleaseHandle() => PdhCloseQuery(handle) == 0;
    }

    [DllImport("pdh.dll", EntryPoint = "PdhOpenQueryW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhOpenQuery(string? dataSource, nuint userData, out PdhQuery query);

    [DllImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint PdhAddEnglishCounter(PdhQuery query, string fullPath, nuint userData, out nint counter);

    [DllImport("pdh.dll", ExactSpelling = true)]
    private static extern uint PdhCollectQueryData(PdhQuery query);

    [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW", ExactSpelling = true)]
    private static extern uint PdhGetFormattedCounterArray(nint counter, uint format, ref uint size, out uint count, nint buffer);

    [DllImport("pdh.dll", ExactSpelling = true)]
    private static extern uint PdhCloseQuery(nint query);
}
