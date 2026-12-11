using System.Diagnostics;
using System.Text;
using EdgeAppSwitcher.Models;
using EdgeAppSwitcher.Services;
namespace EdgeAppSwitcher.Platforms.Windows;

public sealed class WindowsWindowService : IWindowService
{
    // AI Agent Generated(for Enrico): retain the native delegate and synchronize foreground history with enumeration.
    private readonly WindowRecency _recency = new();
    private readonly NativeMethods.WinEventProc _foregroundCallback;
    private nint _foregroundHook;

    public WindowsWindowService()
    {
        // AI Agent Generated(for Enrico): keep the callback rooted until tracking is stopped.
        _foregroundCallback = ForegroundChanged;
    }

    public void StartTracking()
    {
        // AI Agent Generated(for Enrico): install on the UI thread, which provides the required message loop.
        if (_foregroundHook != 0) return;
        _foregroundHook = NativeMethods.SetWinEventHook(3, 3, 0, _foregroundCallback, 0, 0, 2);
        if (_foregroundHook == 0) Debug.WriteLine("Foreground hook unavailable; using polling and Z order.");
        RecordForeground(NativeMethods.GetForegroundWindow());
    }

    public void StopTracking()
    {
        // AI Agent Generated(for Enrico): release the hook on the UI thread that installed it.
        if (_foregroundHook != 0) NativeMethods.UnhookWinEvent(_foregroundHook);
        _foregroundHook = 0;
    }

    private void ForegroundChanged(nint hook, uint eventType, nint window, int objectId, int childId, uint threadId, uint time)
    {
        // AI Agent Generated(for Enrico): never let managed exceptions escape a native callback.
        try { RecordForeground(window); }
        catch (Exception ex) { Debug.WriteLine($"Foreground tracking failed: {ex.Message}"); }
    }

    private void RecordForeground(nint window)
    {
        // AI Agent Generated(for Enrico): attribute an owned modal popup's activation to its taskbar window.
        if (window == 0) return;
        NativeMethods.GetWindowThreadProcessId(window, out var pid);
        if (pid == 0 || pid == Environment.ProcessId) return;
        if (!IsTaskbarWindow(window, pid)) window = NativeMethods.GetAncestor(window, 3);
        if (window == 0 || !IsTaskbarWindow(window, pid)) return;
        _recency.Record(window, pid);
    }

    private static bool IsTaskbarWindow(nint window, uint pid)
    {
        // AI Agent Generated(for Enrico): omit cloaked desktop windows, owned helpers and shell/tool surfaces.
        NativeMethods.DwmGetWindowAttribute(window, 14, out var cloaked, sizeof(int));
        return TaskbarWindowPolicy.IsEligible(NativeMethods.IsWindowVisible(window), cloaked != 0,
            window == NativeMethods.GetShellWindow(), pid == Environment.ProcessId,
            (uint)NativeMethods.GetWindowLong(window, -20), NativeMethods.GetWindow(window, 4) != 0);
    }

    public async Task<byte[]?> GetIconAsync(WindowInfo window)
    {
        // AI Agent Generated(for Enrico): load executable shell thumbnails with safe fallbacks.
        try
        {
            using var process = Process.GetProcessById((int)window.ProcessId);
            var path = process.MainModule?.FileName;
            if (string.IsNullOrEmpty(path)) return null;
            var file = await global::Windows.Storage.StorageFile.GetFileFromPathAsync(path);
            using var thumbnail = await file.GetThumbnailAsync(global::Windows.Storage.FileProperties.ThumbnailMode.SingleItem, 48);
            if (thumbnail is null || thumbnail.Size == 0) return null;
            using var reader = new global::Windows.Storage.Streams.DataReader(thumbnail.GetInputStreamAt(0));
            var bytes = new byte[checked((int)thumbnail.Size)];
            await reader.LoadAsync((uint)bytes.Length);
            reader.ReadBytes(bytes);
            return bytes;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException
            or IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException or ArgumentException)
        {
            return null;
        }
    }

    public IReadOnlyList<WindowInfo> GetWindows()
    {
        // AI Agent Generated(for Enrico): enumerate taskbar-eligible windows and order them by observed recency.
        var currentPid = (uint)Environment.ProcessId;
        var windows = new List<WindowInfo>();
        NativeMethods.EnumWindows((hWnd, _) =>
        {
            var length = NativeMethods.GetWindowTextLength(hWnd);
            if (length <= 0) return true;
            NativeMethods.GetWindowThreadProcessId(hWnd, out var pid);
            if (pid == 0 || pid == currentPid) return true;
            if (!IsTaskbarWindow(hWnd, pid)) return true;
            try
            {
                var sb = new StringBuilder(length + 1);
                NativeMethods.GetWindowText(hWnd, sb, sb.Capacity);
                var title = sb.ToString().Trim();
                if (string.IsNullOrWhiteSpace(title)) return true;
                using var process = Process.GetProcessById((int)pid);
                windows.Add(new WindowInfo(hWnd, pid, process.ProcessName, title));
            }
            catch { /* Process may disappear or be inaccessible during enumeration. */ }
            return true;
        }, 0);

        var zOrder = new Dictionary<nint, int>();
        for (var handle = NativeMethods.GetTopWindow(0); handle != 0 && zOrder.Count < 4096 && !zOrder.ContainsKey(handle);
            handle = NativeMethods.GetWindow(handle, 2)) zOrder[handle] = zOrder.Count;
        if (_foregroundHook == 0) RecordForeground(NativeMethods.GetForegroundWindow());
        return _recency.Order(windows.OrderBy(w => zOrder.GetValueOrDefault(w.Handle, int.MaxValue)).ToArray());
    }

    public bool Activate(WindowInfo window)
    {
        // AI Agent Generated(for Enrico): avoid activating a destroyed or reused native handle.
        if (!DesktopNative.IsWindow(window.Handle)) return false;
        NativeMethods.GetWindowThreadProcessId(window.Handle, out var pid);
        if (pid != window.ProcessId) return false;
        if (NativeMethods.IsIconic(window.Handle)) NativeMethods.ShowWindow(window.Handle, NativeMethods.SW_RESTORE);
        var activated = NativeMethods.SetForegroundWindow(window.Handle);
        if (activated) _recency.Record(window.Handle, window.ProcessId);
        return activated;
    }
}
