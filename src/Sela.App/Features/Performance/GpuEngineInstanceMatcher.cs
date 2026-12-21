using System.Globalization;
using System.Text.RegularExpressions;

namespace Sela.App.Features.Performance;

internal readonly record struct GpuEngineInstance(uint ProcessId, uint PhysicalAdapterIndex, uint EngineIndex);

internal static partial class GpuEngineInstanceMatcher
{
    internal static bool TryMatch(string name, ulong adapterLuid, out GpuEngineInstance instance)
    {
        instance = default;
        var match = InstancePattern().Match(name);
        if (!match.Success ||
            !uint.TryParse(match.Groups[1].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var processId) ||
            !uint.TryParse(match.Groups[2].ValueSpan, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var high) ||
            !uint.TryParse(match.Groups[3].ValueSpan, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var low) ||
            (((ulong)high << 32) | low) != adapterLuid ||
            !uint.TryParse(match.Groups[4].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var physical) ||
            !uint.TryParse(match.Groups[5].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out var engine))
        {
            return false;
        }

        instance = new GpuEngineInstance(processId, physical, engine);
        return true;
    }

    [GeneratedRegex(@"\Apid_([0-9]+)_luid_0x([0-9a-f]{1,8})_0x([0-9a-f]{1,8})_phys_([0-9]+)_eng_([0-9]+)_engtype_.+\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InstancePattern();
}
