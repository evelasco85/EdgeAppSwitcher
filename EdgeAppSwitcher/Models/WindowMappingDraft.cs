namespace EdgeAppSwitcher.Models;

// AI Agent Generated(for Enrico): testable, memory-only mapping selection rules independent of popup controls.
public sealed class WindowMappingDraft
{
    private readonly Dictionary<string, string> _parents = [];
    private readonly HashSet<string> _available;
    private readonly HashSet<string> _selected;
    private readonly HashSet<string> _original;

    public WindowMappingDraft(List<MenuEntry> items, IEnumerable<string> selected)
    {
        // AI Agent Generated(for Enrico): normalize older child-only selections by adding their parent.
        _available = items.SelectMany(i => new[] { i }.Concat(i.Children ?? [])).Select(i => i.Id).ToHashSet();
        foreach (var parent in items)
            foreach (var child in parent.Children ?? []) _parents[child.Id] = parent.Id;
        _selected = selected.Where(_available.Contains).ToHashSet();
        foreach (var child in _selected.ToArray())
            if (_parents.TryGetValue(child, out var parent)) _selected.Add(parent);
        _original = _selected.ToHashSet();
    }

    public bool IsSelected(string id) => _selected.Contains(id);
    public bool HasChanges => !_selected.SetEquals(_original);

    public void Select(string id, bool value)
    {
        // AI Agent Generated(for Enrico): child selection implies its parent; parent selection never selects children.
        if (!_available.Contains(id)) throw new ArgumentException("Unknown menu mapping target.", nameof(id));
        if (value)
        {
            _selected.Add(id);
            if (_parents.TryGetValue(id, out var parent)) _selected.Add(parent);
        }
        else if (!_parents.Any(p => p.Value == id && _selected.Contains(p.Key))) _selected.Remove(id);
    }

    public HashSet<string> Snapshot()
    {
        // AI Agent Generated(for Enrico): commit a detached selection without exposing the live draft.
        return _selected.ToHashSet();
    }
}
