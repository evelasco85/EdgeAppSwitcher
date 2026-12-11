using System.Text.Json;
using EdgeAppSwitcher.Models;

namespace EdgeAppSwitcher.Services;

// AI Agent Generated(for Enrico): store menu settings separately from the editor's working copy.
public sealed class MenuSettings
{
    private readonly string _path;

    public MenuSettings(string path)
    {
        // AI Agent Generated(for Enrico): allow isolated persistence checks without application storage.
        _path = path;
    }

    public List<MenuEntry> Load()
    {
        // AI Agent Generated(for Enrico): use defaults on first launch and report invalid saved settings to the caller.
        if (!File.Exists(_path)) return MenuEntry.Defaults();
        var items = JsonSerializer.Deserialize<List<MenuEntry>>(File.ReadAllText(_path));
        items = UpgradeLegacy(items);
        Validate(items);
        return items!;
    }

    public void Save(List<MenuEntry> items)
    {
        // AI Agent Generated(for Enrico): replace settings only after the complete new file is written.
        Validate(items);
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(items));
        File.Move(temporary, _path, true);
    }

    public static List<MenuEntry>? UpgradeLegacy(List<MenuEntry>? items)
    {
        // AI Agent Generated(for Enrico): tolerate obsolete system sub-menus while preserving all user-defined hierarchies.
        return items?.Select(i =>
        {
            // AI Agent Generated(for Enrico): normalize old system entries without mutating the deserialized document.
            var upgraded = i is { Id: "close", Title: "Close menu" } or { Id: "shared", Title: "Shared menu" }
                ? i with { Id = "shared", Title = "Shared" } : i;
            return upgraded is { IsSystem: true } ? upgraded with { Children = null } : upgraded;
        }).ToList();
    }

    public static void Validate(List<MenuEntry>? items, string? parentId = null)
    {
        // AI Agent Generated(for Enrico): report the actual menu validation failure so startup can explain why loading failed.
        if (items is null) throw new InvalidDataException("The profile has no menu item list.");
        if (items.Any(i => i is null)) throw new InvalidDataException("The menu contains a null item.");
        if (items.Any(i => string.IsNullOrWhiteSpace(i.Title))) throw new InvalidDataException("A menu item has an empty name.");
        if (items.Any(i => string.IsNullOrWhiteSpace(i.Id))) throw new InvalidDataException("A menu item has no ID.");
        if (items.Select(i => i.Id).Distinct().Count() != items.Count) throw new InvalidDataException("The menu contains duplicate item IDs.");
        if (items.Any(i => !i.IsSystem && (!Guid.TryParse(i.Id, out var id) || id == Guid.Empty)))
            throw new InvalidDataException("A user-defined menu item has an invalid or empty GUID.");
        if (items.Where(i => !i.IsSystem).Select(i => Guid.Parse(i.Id)).Distinct().Count() != items.Count(i => !i.IsSystem))
            throw new InvalidDataException("User-defined menu items contain duplicate GUIDs.");
        if (parentId is null && (items.Count(i => i.Id == "refresh" && i.Title == "Refresh windows") != 1 ||
            items.Count(i => i.Id == "shared" && i.Title == "Shared") != 1))
            throw new InvalidDataException("The menu is missing a required system item, or a system item has been renamed.");
        // AI Agent Generated(for Enrico): enforce parent links and unique IDs across the entire menu hierarchy.
        var identities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ValidateHierarchy(items, parentId, identities, parentId is null ? 0 : 1);
    }

    private static void ValidateHierarchy(List<MenuEntry> items, string? parentId, HashSet<string> identities, int level)
    {
        // AI Agent Generated(for Enrico): validate descendants with the same rules while allowing empty child lists.
        foreach (var item in items)
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.Id))
                throw new InvalidDataException("A menu or sub-menu item has a missing name or ID.");
            if (item.ParentId != parentId) throw new InvalidDataException($"Incorrect parent ID for menu item '{item.Title}'.");
            if (parentId is not null && item.IsSystem) throw new InvalidDataException("System-defined items belong only to the top-level menu.");
            // AI Agent Generated(for Enrico): system-defined actions cannot own sub-menu items.
            if (item.IsSystem && item.Children?.Count > 0) throw new InvalidDataException($"System-defined item '{item.Title}' cannot have sub-menu items.");
            var identity = item.Id;
            if (!item.IsSystem)
            {
                if (!Guid.TryParse(item.Id, out var id) || id == Guid.Empty)
                    throw new InvalidDataException($"Invalid GUID for menu item '{item.Title}'.");
                identity = id.ToString();
            }
            if (!identities.Add(identity)) throw new InvalidDataException("Duplicate item IDs or a cycle were found in the menu hierarchy.");
            // AI Agent Generated(for Enrico): support Menu > Sub-menu only; deeper nesting is reserved for future work.
            if (level >= 1 && item.Children?.Count > 0) throw new InvalidDataException("Nesting stops at the sub-menu level.");
            if (item.Children is not null) ValidateHierarchy(item.Children, item.Id, identities, level + 1);
        }
    }
}
