namespace EdgeAppSwitcher.Models;

public sealed record WindowInfo(nint Handle, uint ProcessId, string ProcessName, string Title);
