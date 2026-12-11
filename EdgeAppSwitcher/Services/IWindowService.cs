using EdgeAppSwitcher.Models;
namespace EdgeAppSwitcher.Services;
public interface IWindowService
{
    // AI Agent Generated(for Enrico): enumerate individual windows for direct overview activation.
    IReadOnlyList<WindowInfo> GetWindows();
    bool Activate(WindowInfo window);
    // AI Agent Generated(for Enrico): expose icons without leaking Windows types into the UI.
    Task<byte[]?> GetIconAsync(WindowInfo window);
    // AI Agent Generated(for Enrico): foreground hooks must start and stop on the UI thread.
    void StartTracking();
    void StopTracking();
}
