using System.Text.Json;
using EdgeAppSwitcher.Models;

namespace EdgeAppSwitcher.Services;

// AI Agent Generated(for Enrico): retain profile file references even when external files disappear.
public sealed record ProfileReference(Guid Id, string Name, string FilePath);
public sealed record ProfileIndex(List<ProfileReference> Profiles, Guid? ActiveId);
// AI Agent Generated(for Enrico): represent startup failures as recoverable data rather than escaping lifecycle callbacks.
public sealed record ProfileLoadResult(ProfileReference? Reference, SettingsProfile? Profile, string? Error);

// AI Agent Generated(for Enrico): persist ordered file references separately from portable profile documents.
public sealed class ProfileCatalog(string directory)
{
    private string IndexPath => Path.Combine(directory, "profile-index.json");

    public ProfileLoadResult LoadCurrent()
    {
        // AI Agent Generated(for Enrico): retain the failed reference and reason so recovery can offer other listed profiles.
        ProfileReference? active = null;
        try
        {
            var index = Load();
            active = index.Profiles.FirstOrDefault(p => p.Id == index.ActiveId);
            return new(active, active is null ? null : Read(active), null);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            return new(active, null, ex.Message);
        }
    }

    public ProfileIndex Load()
    {
        // AI Agent Generated(for Enrico): migrate older snapshots once without changing the original collection file.
        if (File.Exists(IndexPath))
        {
            var index = JsonSerializer.Deserialize<ProfileIndex>(File.ReadAllText(IndexPath))
                ?? throw new InvalidDataException("The profile list is empty or invalid.");
            ValidateIndex(index);
            return index;
        }
        var references = new List<ProfileReference>();
        foreach (var profile in new ProfileSettings(Path.Combine(directory, "profiles.json")).Load())
        {
            var location = Path.Combine(directory, "Profiles", profile.Id + ".json");
            if (!File.Exists(location)) WriteProfile(location, profile);
            references.Add(new(profile.Id, profile.Name, location));
        }
        var migrated = new ProfileIndex(references, null);
        Save(migrated);
        return migrated;
    }

    public void Save(ProfileIndex index)
    {
        // AI Agent Generated(for Enrico): write order and active selection only after validating references.
        ValidateIndex(index);
        WriteJson(IndexPath, index);
    }

    public SettingsProfile Read(ProfileReference reference)
    {
        // AI Agent Generated(for Enrico): inspect the referenced file every time rather than using a stale snapshot.
        SettingsProfile profile;
        try
        {
            profile = JsonSerializer.Deserialize<SettingsProfile>(File.ReadAllText(reference.FilePath))
                ?? throw new InvalidDataException("Profile file is empty.");
        }
        catch (JsonException ex)
        {
            // AI Agent Generated(for Enrico): explain malformed profile documents without replacing their contents.
            throw new InvalidDataException($"Profile file could not be read: {ex.Message}", ex);
        }
        // AI Agent Generated(for Enrico): keep legacy profile files loadable after the system menu replacement.
        profile = profile with { Items = MenuSettings.UpgradeLegacy(profile.Items)! };
        ValidateProfile(profile);
        return profile;
    }

    public string? Error(ProfileReference reference)
    {
        // AI Agent Generated(for Enrico): preserve missing, inaccessible and malformed references with a useful warning.
        try { Read(reference); return null; }
        // AI Agent Generated(for Enrico): validation failures are diagnostics too, not fatal errors in the Settings grid.
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return ex.Message; }
    }

    public ProfileIndex Import(ProfileIndex index, string filePath, out bool added)
    {
        // AI Agent Generated(for Enrico): deduplicate by normalized Windows file location, not display name.
        var location = Normalize(filePath);
        if (index.Profiles.Any(p => StringComparer.OrdinalIgnoreCase.Equals(Normalize(p.FilePath), location)))
        { added = false; return index; }
        var reference = new ProfileReference(Guid.NewGuid(), Path.GetFileNameWithoutExtension(location), location);
        var profile = Read(reference);
        reference = reference with { Name = profile.Name };
        var next = index with { Profiles = [.. index.Profiles, reference] };
        Save(next);
        added = true;
        return next;
    }

    public ProfileIndex Create(ProfileIndex index, string name, string filePath)
    {
        // AI Agent Generated(for Enrico): start each new profile with its own system-only menu, never another profile's user items.
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException("Enter a profile name.");
        var id = Guid.NewGuid();
        // AI Agent Generated(for Enrico): new files use the exact Save As location and never duplicate a registered file.
        var location = Normalize(filePath);
        if (index.Profiles.Any(p => StringComparer.OrdinalIgnoreCase.Equals(Normalize(p.FilePath), location)))
            throw new InvalidDataException("This file is already in the profile list. Use Save/Update, or choose a different filename.");
        WriteProfile(location, new(id, name.Trim(), DateTimeOffset.UtcNow, MenuEntry.Defaults()));
        var next = new ProfileIndex([.. index.Profiles, new(id, name.Trim(), location)], id);
        Save(next);
        return next;
    }

    public void Update(ProfileReference reference, List<MenuEntry> items)
    {
        // AI Agent Generated(for Enrico): refuse to overwrite an invalid or missing file silently.
        var profile = Read(reference);
        WriteProfile(reference.FilePath, profile with { Items = items.ToList(), SavedAt = DateTimeOffset.UtcNow });
    }

    public ProfileIndex Rename(ProfileIndex index, ProfileReference reference, string name)
    {
        // AI Agent Generated(for Enrico): rename the profile document and registry without changing IDs, path or menu.
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException("Enter a profile name.");
        var original = Read(reference);
        var next = index with { Profiles = index.Profiles.Select(p => p.Id == reference.Id ? p with { Name = name.Trim() } : p).ToList() };
        ValidateIndex(next);
        WriteProfile(reference.FilePath, original with { Name = name.Trim(), SavedAt = DateTimeOffset.UtcNow });
        try { Save(next); }
        catch
        {
            // AI Agent Generated(for Enrico): restore the document if its registry update fails.
            WriteProfile(reference.FilePath, original);
            throw;
        }
        return next;
    }

    private static void ValidateProfile(SettingsProfile profile)
    {
        // AI Agent Generated(for Enrico): portable profiles must contain valid menu identities and system items.
        if (profile.Id == Guid.Empty || string.IsNullOrWhiteSpace(profile.Name)) throw new InvalidDataException("Invalid profile ID or name.");
        try { MenuSettings.Validate(profile.Items); }
        catch (InvalidDataException ex)
        {
            // AI Agent Generated(for Enrico): distinguish invalid menu contents from inaccessible profile documents.
            throw new InvalidDataException($"Profile menu items could not be loaded: {ex.Message}", ex);
        }
    }

    private static void WriteProfile(string location, SettingsProfile profile)
    {
        // AI Agent Generated(for Enrico): keep individual profile files readable and independently portable.
        ValidateProfile(profile);
        WriteJson(location, profile);
    }

    private static void WriteJson<T>(string location, T data)
    {
        // AI Agent Generated(for Enrico): replace files only after a complete temporary write.
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(location))!);
        File.WriteAllText(location + ".tmp", JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(location + ".tmp", location, true);
    }

    private static string Normalize(string location)
    {
        // AI Agent Generated(for Enrico): compare equivalent absolute paths consistently on Windows.
        if (location.StartsWith(@"\\?\", StringComparison.Ordinal)) location = location[4..];
        return Path.GetFullPath(location);
    }

    private static void ValidateIndex(ProfileIndex index)
    {
        // AI Agent Generated(for Enrico): missing files are allowed; duplicate registry identities and locations are not.
        if (index.Profiles is null || index.Profiles.Any(p => p is null || p.Id == Guid.Empty || string.IsNullOrWhiteSpace(p.Name) || string.IsNullOrWhiteSpace(p.FilePath)) ||
            index.Profiles.Select(p => p.Id).Distinct().Count() != index.Profiles.Count ||
            index.Profiles.Select(p => Normalize(p.FilePath)).Distinct(StringComparer.OrdinalIgnoreCase).Count() != index.Profiles.Count ||
            (index.ActiveId is not null && !index.Profiles.Any(p => p.Id == index.ActiveId)))
            throw new InvalidDataException("Invalid profile list or active profile reference.");
    }
}
