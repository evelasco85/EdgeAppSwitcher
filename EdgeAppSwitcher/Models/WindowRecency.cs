namespace EdgeAppSwitcher.Models;

// AI Agent Generated(for Enrico): remember actual foreground changes independently of title or process order.
public sealed class WindowRecency
{
    private readonly object _gate = new();
    private readonly Dictionary<(nint Handle, uint ProcessId), long> _activated = [];
    private long _sequence;

    public void Record(nint handle, uint processId)
    {
        // AI Agent Generated(for Enrico): use monotonic sequence numbers rather than wall-clock timestamps.
        lock (_gate) _activated[(handle, processId)] = ++_sequence;
    }

    public IReadOnlyList<WindowInfo> Order(IReadOnlyList<WindowInfo> windows)
    {
        // AI Agent Generated(for Enrico): keep unobserved windows in initial Z order and forget closed identities.
        lock (_gate)
        {
            var current = windows.Select(w => (w.Handle, w.ProcessId)).ToHashSet();
            foreach (var key in _activated.Keys.Where(key => !current.Contains(key)).ToArray()) _activated.Remove(key);
            return windows.OrderByDescending(w => _activated.GetValueOrDefault((w.Handle, w.ProcessId))).ToArray();
        }
    }
}
