using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Sela.App.Platform;

internal sealed record GpuAdapterChoice(string Id, string Label, ulong Luid);

internal static class GpuAdapterDiscovery
{
    private const int DxgiNotFound = unchecked((int)0x887A0002);
    private const uint SoftwareAdapter = 2;

    // IDXGIFactory1 and IDXGIAdapter1 slots in the native DXGI interface layouts.
    private const int EnumAdapters1Slot = 12;
    private const int GetDesc1Slot = 10;

    internal static IReadOnlyList<GpuAdapterChoice> Enumerate()
    {
        var adapters = new List<GpuAdapterChoice>();
        var occurrences = new Dictionary<string, int>();
        var interfaceId = new Guid("770AAE78-F26F-4DBA-A829-253C83D1B387");
        if (CreateDXGIFactory1(in interfaceId, out var factory) < 0)
        {
            return adapters;
        }

        try
        {
            var enumerate = Method<EnumAdapters1>(factory, EnumAdapters1Slot);
            for (uint index = 0; ; index++)
            {
                var result = enumerate(factory, index, out var adapter);
                if (result == DxgiNotFound)
                {
                    break;
                }

                if (result < 0)
                {
                    Trace.TraceWarning("DXGI adapter enumeration failed: 0x{0:X8}", result);
                    break;
                }

                try
                {
                    if (Method<GetDesc1>(adapter, GetDesc1Slot)(adapter, out var description) < 0 ||
                        (description.Flags & SoftwareAdapter) != 0)
                    {
                        continue;
                    }

                    var hardwareId = $"{description.VendorId:X4}:{description.DeviceId:X4}:{description.SubsystemId:X8}:{description.Revision:X2}";
                    var occurrence = occurrences.GetValueOrDefault(hardwareId);
                    occurrences[hardwareId] = occurrence + 1;
                    var luid = ((ulong)(uint)description.LuidHigh << 32) | description.LuidLow;
                    adapters.Add(new GpuAdapterChoice($"dxgi:{hardwareId}:{occurrence}",
                        $"GPU {adapters.Count + 1}: {description.Description.Trim()}", luid));
                }
                finally
                {
                    Marshal.Release(adapter);
                }
            }
        }
        finally
        {
            Marshal.Release(factory);
        }

        return adapters;
    }

    internal static GpuAdapterChoice? SelectAdapter(IReadOnlyList<GpuAdapterChoice> adapters, string? preferredId)
    {
        var preferred = preferredId is null ? null : adapters.FirstOrDefault(adapter =>
            string.Equals(adapter.Id, preferredId, StringComparison.OrdinalIgnoreCase));
        return preferred ?? adapters.FirstOrDefault();
    }

    private static T Method<T>(nint instance, int slot) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size));

    [DllImport("dxgi.dll", ExactSpelling = true)]
    private static extern int CreateDXGIFactory1(in Guid interfaceId, out nint factory);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int EnumAdapters1(nint factory, uint index, out nint adapter);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetDesc1(nint adapter, out AdapterDescription description);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct AdapterDescription
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint VendorId;
        public uint DeviceId;
        public uint SubsystemId;
        public uint Revision;
        public nuint DedicatedVideoMemory;
        public nuint DedicatedSystemMemory;
        public nuint SharedSystemMemory;
        public uint LuidLow;
        public int LuidHigh;
        public uint Flags;
    }
}
