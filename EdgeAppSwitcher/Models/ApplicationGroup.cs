using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace EdgeAppSwitcher.Models;

public sealed class ApplicationGroup : INotifyPropertyChanged
{
    // AI Agent Generated(for Enrico): retain model identity across automatic refreshes.
    private int _nextIndex;
    private ImageSource? _icon;
    public required string ProcessName { get; init; }
    public required IReadOnlyList<WindowInfo> Windows { get; set; }
    public string DisplayName => ProcessName;
    public int WindowCount => Windows.Count;
    public string CountText => WindowCount.ToString();
    public nint PreviewHandle { get; private set; }
    public event PropertyChangedEventHandler? PropertyChanged;
    public ImageSource? Icon
    {
        // AI Agent Generated(for Enrico): notify the UI when an icon finishes loading.
        get => _icon;
        set { _icon = value; Notify(); }
    }

    public void UpdateWindows(IReadOnlyList<WindowInfo> windows)
    {
        // AI Agent Generated(for Enrico): keep the next surviving window selected after refresh.
        var nextHandle = Windows.Count > 0 ? Windows[_nextIndex % Windows.Count].Handle : 0;
        Windows = windows;
        _nextIndex = Math.Max(0, windows.ToList().FindIndex(w => w.Handle == nextHandle));
        if (!windows.Any(w => w.Handle == PreviewHandle)) PreviewHandle = windows.FirstOrDefault()?.Handle ?? 0;
        Notify(nameof(WindowCount));
        Notify(nameof(CountText));
        Notify(nameof(PreviewHandle));
    }

    private void Notify([CallerMemberName] string? name = null)
    {
        // AI Agent Generated(for Enrico): publish binding changes on the UI thread.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public WindowInfo NextWindow()
    {
        // AI Agent Generated(for Enrico): update the live preview to the activated window.
        if (Windows.Count == 0) throw new InvalidOperationException("Application has no windows.");
        if (_nextIndex >= Windows.Count) _nextIndex = 0;
        var result = Windows[_nextIndex];
        _nextIndex = (_nextIndex + 1) % Windows.Count;
        PreviewHandle = result.Handle;
        Notify(nameof(PreviewHandle));
        return result;
    }
}
