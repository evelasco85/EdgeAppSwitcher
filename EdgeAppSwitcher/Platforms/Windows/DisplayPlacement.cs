using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace EdgeAppSwitcher.Platforms.Windows;

// AI Agent Generated(for Enrico): place the unpackaged app on the preferred Windows display at startup.
internal static class DisplayPlacement
{
    internal static void Place(Microsoft.UI.Xaml.Window window)
    {
        // AI Agent Generated(for Enrico): modal editor placement is managed relative to its owner.
        if (Microsoft.Maui.Controls.Application.Current?.Windows.Any(w => w.Page is EdgeAppSwitcher.Views.IModalForm &&
            ReferenceEquals(w.Handler?.PlatformView, window)) == true) return;
        // AI Agent Generated(for Enrico): prefer XENEON/EDGE, then the smallest secondary display.
        var monitors = new List<(DesktopNative.MonitorInfo Info, string Name)>();
        DesktopNative.EnumDisplayMonitors(0, 0, (nint handle, nint dc, ref DesktopNative.Rect rect, nint data) =>
        {
            var info = new DesktopNative.MonitorInfo { Size = Marshal.SizeOf<DesktopNative.MonitorInfo>() };
            if (DesktopNative.GetMonitorInfo(handle, ref info)) monitors.Add((info, GetName(info.Device)));
            return true;
        }, 0);
        var candidates = monitors.OrderByDescending(m => m.Name.Contains("XENEON", StringComparison.OrdinalIgnoreCase)
                || m.Name.Contains("EDGE", StringComparison.OrdinalIgnoreCase))
            .ThenBy(m => (m.Info.Flags & 1) != 0)
            .ThenBy(m => (long)(m.Info.Work.Right - m.Info.Work.Left) * (m.Info.Work.Bottom - m.Info.Work.Top)).ToArray();
        if (candidates.Length == 0) return;
        var target = candidates[0];
        if ((target.Info.Flags & 1) != 0 && !target.Name.Contains("XENEON", StringComparison.OrdinalIgnoreCase)
            && !target.Name.Contains("EDGE", StringComparison.OrdinalIgnoreCase)) return;
        var work = target.Info.Work;
        var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
        if (DesktopNative.SetWindowPos(hwnd, 0, work.Left, work.Top, work.Right - work.Left, work.Bottom - work.Top, 0x0004 | 0x0010))
            NativeMethods.ShowWindow(hwnd, 3);
    }

    private static string GetName(string device)
    {
        // AI Agent Generated(for Enrico): supplement generic monitor names with the EDID product name.
        var monitor = new DesktopNative.DisplayDevice { Size = Marshal.SizeOf<DesktopNative.DisplayDevice>() };
        if (!DesktopNative.EnumDisplayDevices(device, 0, ref monitor, 0)) return device;
        var name = monitor.Description ?? string.Empty;
        try
        {
            var deviceInterface = new DesktopNative.DisplayDevice { Size = Marshal.SizeOf<DesktopNative.DisplayDevice>() };
            if (!DesktopNative.EnumDisplayDevices(device, 0, ref deviceInterface, 1)) return name;
            var parts = deviceInterface.Id.Split('#');
            if (parts.Length < 3) return name;
            using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + parts[1] + @"\" + parts[2] + @"\Device Parameters");
            if (key?.GetValue("EDID") is byte[] edid && edid.Length >= 128)
                for (var offset = 54; offset <= 108; offset += 18)
                    if (edid[offset] == 0 && edid[offset + 1] == 0 && edid[offset + 3] == 0xfc)
                        name += " " + Encoding.ASCII.GetString(edid, offset + 5, 13).Trim('\0', '\n', '\r', ' ');
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            System.Diagnostics.Debug.WriteLine($"Monitor name unavailable: {ex.Message}");
        }
        return name;
    }
}
