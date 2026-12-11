using System.Text.Json;
using EdgeAppSwitcher.Models;

namespace EdgeAppSwitcher.Services;

// AI Agent Generated(for Enrico): save named snapshots of menu names, GUIDs, ordering and visibility.
public sealed record SettingsProfile(Guid Id, string Name, DateTimeOffset SavedAt, List<MenuEntry> Items);

// AI Agent Generated(for Enrico): validate and atomically persist profile snapshots independently of current settings.
public sealed class ProfileSettings(string path)
{
    public List<SettingsProfile> Load()
    {
        // AI Agent Generated(for Enrico): do not silently overwrite malformed profile files.
        if (!File.Exists(path)) return [];
        var profiles = JsonSerializer.Deserialize<List<SettingsProfile>>(File.ReadAllText(path))
            ?? throw new InvalidDataException("Profile data is empty.");
        // AI Agent Generated(for Enrico): upgrade old snapshots before migration into individual files.
        profiles = profiles.Select(p => p is null ? p! : p with { Items = MenuSettings.UpgradeLegacy(p.Items)! }).ToList();
        Validate(profiles);
        return profiles;
    }

    public void Save(List<SettingsProfile> profiles)
    {
        // AI Agent Generated(for Enrico): validate the complete collection before replacing stored profiles.
        Validate(profiles);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(profiles));
        File.Move(path + ".tmp", path, true);
    }

    private static void Validate(List<SettingsProfile> profiles)
    {
        // AI Agent Generated(for Enrico): enforce unique profile identities and names plus valid menus.
        if (profiles.Any(p => p is null || p.Id == Guid.Empty || string.IsNullOrWhiteSpace(p.Name)) ||
            profiles.Select(p => p.Id).Distinct().Count() != profiles.Count ||
            profiles.Select(p => p.Name.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() != profiles.Count)
            throw new InvalidDataException("Profiles require unique names and GUIDs.");
        foreach (var profile in profiles) MenuSettings.Validate(profile.Items);
    }
}
