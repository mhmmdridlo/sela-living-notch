using System.Drawing;
using System.Runtime.InteropServices;

namespace Sela.App.Platform;

internal sealed record MonitorChoice(string Id, string Label, nint Handle, Rectangle WorkArea, bool IsPrimary);

internal static class MonitorService
{
    private const uint DeviceInterfaceName = 1;
    private const uint AttachedToDesktop = 1;
    private const uint PrimaryMonitor = 1;
    private const uint MoveWithoutActivation = 0x0015; // NOSIZE | NOZORDER | NOACTIVATE

    internal static MonitorChoice[] Enumerate()
    {
        var monitors = new List<MonitorChoice>();

        EnumDisplayMonitors(0, 0, (monitor, _, _, _) =>
        {
            var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfo(monitor, ref info) && info.Work.Right > info.Work.Left &&
                info.Work.Bottom > info.Work.Top)
            {
                monitors.Add(Describe(monitor, info));
            }

            return true;
        }, 0);

        return monitors.ToArray();
    }

    internal static MonitorChoice? SelectMonitor(IReadOnlyList<MonitorChoice> monitors, string? monitorId)
    {
        if (monitorId is not null)
        {
            var preferred = monitors.FirstOrDefault(monitor =>
                string.Equals(monitor.Id, monitorId, StringComparison.OrdinalIgnoreCase));
            if (preferred is not null)
            {
                return preferred;
            }
        }

        // Fallback applies only to this placement. Never replace the saved preference.
        return monitors.FirstOrDefault(monitor => monitor.IsPrimary) ?? monitors.FirstOrDefault();
    }

    internal static (double Width, double Height)? Position(nint window, string? monitorId, double horizontalPosition, double expandedWidthDip, double widthDip)
    {
        var target = SelectMonitor(Enumerate(), monitorId);
        if (target is null)
        {
            return null;
        }

        var work = target.WorkArea;
        if (MonitorFromWindow(window, 2) != target.Handle) // MONITOR_DEFAULTTONEAREST
        {
            // Move first so WPF gets the destination monitor's DPI.
            SetWindowPos(window, 0, work.Left, work.Top, 0, 0, MoveWithoutActivation);
        }

        var dpi = GetDpiForWindow(window);
        var scale = (dpi == 0 ? 96 : dpi) / 96.0;
        var expandedWidth = Math.Min(work.Width, expandedWidthDip * scale);
        var width = Math.Min(work.Width, widthDip * scale);
        var center = expandedWidth / 2 + (work.Width - expandedWidth) * horizontalPosition;
        var left = work.Left + (int)Math.Round(Math.Clamp(center - width / 2, 0, work.Width - width));
        SetWindowPos(window, 0, left, work.Top, 0, 0, MoveWithoutActivation);
        return (work.Width / scale, work.Height / scale);
    }

    private static MonitorChoice Describe(nint handle, MonitorInfo info)
    {
        var work = Rectangle.FromLTRB(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom);
        var primary = (info.Flags & PrimaryMonitor) != 0;
        var display = info.DeviceName.Split('\\').Last();
        var primarySuffix = primary ? " - Utama" : "";
        for (uint index = 0; ; index++)
        {
            var device = new DisplayDevice { Size = (uint)Marshal.SizeOf<DisplayDevice>() };
            if (!EnumDisplayDevices(info.DeviceName, index, ref device, DeviceInterfaceName))
            {
                break;
            }

            if ((device.StateFlags & AttachedToDesktop) != 0 && !string.IsNullOrWhiteSpace(device.DeviceId))
            {
                var label = string.IsNullOrWhiteSpace(device.DeviceString) ? display : $"{device.DeviceString} ({display})";
                return new MonitorChoice(device.DeviceId, label + primarySuffix, handle, work, primary);
            }
        }

        return new MonitorChoice(info.DeviceName, display + primarySuffix, handle, work, primary);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorRectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfo
    {
        public uint Size;
        public MonitorRectangle Bounds;
        public MonitorRectangle Work;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public uint Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool MonitorCallback(nint monitor, nint deviceContext, nint bounds, nint data);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(nint deviceContext, nint clip, MonitorCallback callback, nint data);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint MonitorFromWindow(nint window, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [DllImport("user32.dll", EntryPoint = "EnumDisplayDevicesW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(string device, uint index, ref DisplayDevice displayDevice, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetDpiForWindow(nint window);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
}
