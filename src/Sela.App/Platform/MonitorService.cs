using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Sela.App.Platform;

internal sealed record MonitorChoice(string Id, string Label, Screen Screen);

internal static class MonitorService
{
    private const uint DeviceInterfaceName = 1;
    private const uint AttachedToDesktop = 1;
    private const uint MoveWithoutActivation = 0x0015; // NOSIZE | NOZORDER | NOACTIVATE

    internal static MonitorChoice[] Enumerate() => Screen.AllScreens.Select(Describe).ToArray();

    internal static void Position(nint window, string? monitorId, double horizontalPosition, double widthDip)
    {
        var target = monitorId is null ? null : Enumerate().FirstOrDefault(
            monitor => string.Equals(monitor.Id, monitorId, StringComparison.OrdinalIgnoreCase))?.Screen;
        target ??= Screen.PrimaryScreen;
        if (target is null)
        {
            return;
        }

        var work = ReadWorkingArea(target);
        if (Screen.FromHandle(window).DeviceName != target.DeviceName)
        {
            // Move first so WPF gets the destination monitor's DPI.
            SetWindowPos(window, 0, work.Left, work.Top, 0, 0, MoveWithoutActivation);
        }

        var dpi = GetDpiForWindow(window);
        var scale = (dpi == 0 ? 96 : dpi) / 96.0;
        var availableWidth = Math.Max(0, work.Width - widthDip * scale);
        var left = work.Left + (int)Math.Round(availableWidth * horizontalPosition);
        var top = work.Top + (int)Math.Round(8 * scale);
        SetWindowPos(window, 0, left, top, 0, 0, MoveWithoutActivation);
    }

    private static System.Drawing.Rectangle ReadWorkingArea(Screen screen)
    {
        var bounds = screen.Bounds;
        var center = new MonitorPoint(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
        var handle = MonitorFromPoint(center, 2); // MONITOR_DEFAULTTONEAREST
        var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        return handle != 0 && GetMonitorInfo(handle, ref info)
            ? System.Drawing.Rectangle.FromLTRB(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom)
            : screen.WorkingArea;
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct MonitorPoint(int X, int Y);

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorRectangle
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public uint Size;
        public MonitorRectangle Bounds;
        public MonitorRectangle Work;
        public uint Flags;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint MonitorFromPoint(MonitorPoint point, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    private static MonitorChoice Describe(Screen screen)
    {
        for (uint index = 0; ; index++)
        {
            var device = new DisplayDevice { Size = (uint)Marshal.SizeOf<DisplayDevice>() };
            if (!EnumDisplayDevices(screen.DeviceName, index, ref device, DeviceInterfaceName))
            {
                break;
            }

            if ((device.StateFlags & AttachedToDesktop) != 0 && !string.IsNullOrWhiteSpace(device.DeviceId))
            {
                return new MonitorChoice(device.DeviceId, Label(screen, device.DeviceString), screen);
            }
        }

        return new MonitorChoice(screen.DeviceName, Label(screen, null), screen);
    }

    private static string Label(Screen screen, string? name)
    {
        var display = screen.DeviceName.Split('\\').Last();
        var label = string.IsNullOrWhiteSpace(name) ? display : $"{name} ({display})";
        return screen.Primary ? $"{label} - Utama" : label;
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

    [DllImport("user32.dll", EntryPoint = "EnumDisplayDevicesW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayDevices(string device, uint index, ref DisplayDevice displayDevice, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetDpiForWindow(nint window);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
}
