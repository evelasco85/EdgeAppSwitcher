namespace EdgeAppSwitcher.Models;

// AI Agent Generated(for Enrico): distinguish fixed application actions from user-defined labels.
public sealed record MenuEntry(string Id, string Title, bool IsVisible = true, List<MenuEntry>? Children = null, string? ParentId = null)
{
    // AI Agent Generated(for Enrico): protect the updated system items.
    public bool IsSystem => Id is "refresh" or "shared";

    public static List<MenuEntry> Defaults() =>
        // AI Agent Generated(for Enrico): preserve the application's original menu actions.
        [new("refresh", "Refresh windows"), new("shared", "Shared")];

    public static List<MenuEntry> CopyTree(IEnumerable<MenuEntry> items)
    {
        // AI Agent Generated(for Enrico): isolate nested editor drafts from parent drafts and saved profile snapshots.
        return items.Select(i => i with { Children = i.Children is null ? null : CopyTree(i.Children) }).ToList();
    }

    public static bool SameTree(IReadOnlyList<MenuEntry> left, IReadOnlyList<MenuEntry> right)
    {
        // AI Agent Generated(for Enrico): detect actual nested edits, including reverting to the saved hierarchy.
        if (left.Count != right.Count) return false;
        for (var i = 0; i < left.Count; i++)
        {
            var a = left[i];
            var b = right[i];
            if (a.Id != b.Id || a.Title != b.Title || a.IsVisible != b.IsVisible || a.ParentId != b.ParentId ||
                !SameTree(a.Children ?? [], b.Children ?? [])) return false;
        }
        return true;
    }
}
