using System.Windows.Input;
using EdgeAppSwitcher.Models;
using EdgeAppSwitcher.Services;
using EdgeAppSwitcher.ViewModels;

// AI Agent Generated(for Enrico): exercise production logic without a running Windows UI.
internal static class Program
{
    private static WindowInfo Window(int handle, uint pid = 1, string process = "editor", string? title = null)
    {
        // AI Agent Generated(for Enrico): construct distinct native window identities for overview scenarios.
        return new WindowInfo(handle, pid, process, title ?? $"Window {handle}");
    }

    private static void Check(bool condition, string message)
    {
        // AI Agent Generated(for Enrico): fail the process if a regression is found.
        if (!condition) throw new InvalidOperationException(message);
    }

    private static async Task Main()
    {
        // AI Agent Generated(for Enrico): verify saved ordering, draft isolation, and protected system actions.
        var menuDirectory = Path.Combine(Path.GetTempPath(), "EdgeMenuTest-" + Guid.NewGuid());
        try
        {
            var settings = new MenuSettings(Path.Combine(menuDirectory, "menu.json"));
            var initialMenu = settings.Load();
            // AI Agent Generated(for Enrico): share editor data structures while preserving unique IDs and one-level parent links.
            var parentId = Guid.NewGuid().ToString();
            var childId = Guid.NewGuid().ToString();
            var tree = MenuEntry.Defaults();
            tree.Add(new MenuEntry(parentId, "Application group", Children: [new MenuEntry(childId, "Application", ParentId: parentId)]));
            MenuSettings.Validate(tree);
            // AI Agent Generated(for Enrico): child checks select only their parent, while parent checks never select children.
            var siblingId = Guid.NewGuid().ToString();
            var mappingTree = MenuEntry.CopyTree(tree);
            mappingTree[2].Children!.Add(new MenuEntry(siblingId, "Other application", ParentId: parentId));
            var mappingDraft = new WindowMappingDraft(mappingTree, []);
            mappingDraft.Select(parentId, true);
            Check(mappingDraft.IsSelected(parentId) && !mappingDraft.IsSelected(childId) && !mappingDraft.IsSelected(siblingId),
                "Selecting a parent must not select any child.");
            mappingDraft.Select(parentId, false);
            Check(!mappingDraft.HasChanges, "Reverting selections must clear the unsaved state.");
            mappingDraft.Select(childId, true);
            Check(mappingDraft.IsSelected(parentId) && mappingDraft.IsSelected(childId) && !mappingDraft.IsSelected(siblingId),
                "Selecting a child must select its own parent without selecting a sibling.");
            mappingDraft.Select(parentId, false);
            Check(mappingDraft.IsSelected(parentId) && mappingDraft.IsSelected(childId), "Selected children must retain their required parent.");
            mappingDraft.Select(childId, false);
            Check(mappingDraft.IsSelected(parentId) && !mappingDraft.IsSelected(childId), "Unchecking a child must not automatically uncheck its parent.");
            var oldMapping = new WindowMappingDraft(mappingTree, [childId]);
            Check(oldMapping.IsSelected(parentId) && !oldMapping.HasChanges, "Existing child-only mappings must normalize to parent selection without a false dirty prompt.");
            var selectionCopy = oldMapping.Snapshot();
            selectionCopy.Clear();
            Check(oldMapping.IsSelected(childId), "Selection snapshots must not mutate live drafts.");
            MenuSettings.Validate([], parentId);
            var isolatedDraft = MenuEntry.CopyTree(tree);
            Check(MenuEntry.SameTree(isolatedDraft, tree), "A copied menu draft must have the same hierarchy.");
            isolatedDraft[2].Children![0] = isolatedDraft[2].Children![0] with { Title = "Renamed child", IsVisible = false };
            Check(tree[2].Children![0].Title == "Application" && !MenuEntry.SameTree(isolatedDraft, tree),
                "Child edits must not leak into a saved hierarchy or parent draft.");
            settings.Save(tree);
            Check(MenuEntry.SameTree(settings.Load(), tree), "Profile menu persistence must preserve child IDs, parents, order and names.");
            foreach (var invalidTree in new[]
            {
                tree.Select(i => i.Id == parentId ? i with { Children = [new MenuEntry(childId, "Wrong parent", ParentId: "other")] } : i).ToList(),
                tree.Append(new MenuEntry(childId, "Duplicate across levels")).ToList(),
                // AI Agent Generated(for Enrico): reject sub-menu ownership by either system-defined action.
                tree.Select(i => i.Id == "refresh" ? i with { Children = [new MenuEntry(Guid.NewGuid().ToString(), "Forbidden", ParentId: "refresh")] } : i).ToList(),
                tree.Select(i => i.Id == "shared" ? i with { Children = [new MenuEntry(Guid.NewGuid().ToString(), "Forbidden", ParentId: "shared")] } : i).ToList(),
                tree.Select(i => i.Id == parentId ? i with { Children = [new MenuEntry(childId, "Child", ParentId: parentId,
                    Children: [new MenuEntry(Guid.NewGuid().ToString(), "Grandchild", ParentId: childId)])] } : i).ToList(),
                tree.Select(i => i.Id == parentId ? i with { Children = [new MenuEntry("refresh", "Refresh windows", ParentId: parentId)] } : i).ToList()
            })
            {
                var rejectedHierarchy = false;
                try { settings.Save(invalidTree); }
                catch (InvalidDataException) { rejectedHierarchy = true; }
                Check(rejectedHierarchy && MenuEntry.SameTree(settings.Load(), tree),
                    "Invalid parent links, duplicate IDs, system children and deeper nesting must not replace the saved hierarchy.");
            }
            settings.Save(initialMenu);
            // AI Agent Generated(for Enrico): migrate the retired system item without disturbing user entries or visibility.
            var legacyUser = new MenuEntry(Guid.NewGuid().ToString(), "Private item");
            var upgraded = MenuSettings.UpgradeLegacy([legacyUser, new("close", "Close menu", false), new("refresh", "Refresh windows")])!;
            MenuSettings.Validate(upgraded);
            Check(upgraded[0] == legacyUser && upgraded[1] == new MenuEntry("shared", "Shared", false),
                "Replacing Close menu must preserve order, user identities and visibility.");
            Check(upgraded[1].IsSystem && !MenuEntry.Defaults().Any(i => i.Id == "close"), "Shared menu must be protected and Close menu retired.");
            // AI Agent Generated(for Enrico): older files without visibility fields must retain their visible menu.
            var legacy = System.Text.Json.JsonSerializer.Deserialize<MenuEntry>("{\"Id\":\"refresh\",\"Title\":\"Refresh windows\"}");
            Check(legacy?.IsVisible == true, "Existing menu settings must default to visible.");
            var draft = initialMenu.ToList();
            // AI Agent Generated(for Enrico): preserve GUID identity through save, reorder and reload.
            var userId = Guid.NewGuid();
            draft.Insert(0, new MenuEntry(userId.ToString(), "My item"));
            draft.Reverse();
            Check(settings.Load().SequenceEqual(initialMenu), "Unsaved edits must not affect stored settings.");
            settings.Save(draft);
            Check(settings.Load().SequenceEqual(draft), "Saved menu must retain labels and ordering.");
            // AI Agent Generated(for Enrico): renaming must retain GUID identity and remain isolated until saved.
            var userPosition = draft.FindIndex(i => !i.IsSystem);
            draft[userPosition] = draft[userPosition] with { Title = "Renamed item" };
            Check(settings.Load()[userPosition].Title == "My item", "Draft renames must not modify committed settings.");
            settings.Save(draft);
            Check(settings.Load()[userPosition].Title == "Renamed item" && Guid.Parse(settings.Load()[userPosition].Id) == userId,
                "Saved renames must preserve the item's GUID.");
            // AI Agent Generated(for Enrico): hide and restore both user and protected system items without deleting them.
            var visibleDraft = draft.ToList();
            draft = draft.Select(i => i with { IsVisible = false }).ToList();
            Check(settings.Load().All(i => i.IsVisible), "Unsaved visibility changes must remain isolated.");
            settings.Save(draft);
            Check(settings.Load().Count == draft.Count && settings.Load().All(i => !i.IsVisible), "Hidden items must survive save and reload.");
            draft = visibleDraft;
            settings.Save(draft);
            foreach (var invalid in new[]
            {
                draft.Where(i => i.Id != "shared").ToList(),
                draft.Append(draft[0]).ToList(),
                draft.Select(i => i.Id == "refresh" ? i with { Title = "Changed" } : i).ToList(),
                // AI Agent Generated(for Enrico): reject invalid IDs and duplicate GUIDs in different formats.
                draft.Append(new MenuEntry("not-a-guid", "Invalid")).ToList(),
                draft.Append(new MenuEntry(Guid.Empty.ToString(), "Empty ID")).ToList(),
                draft.Select(i => i.IsSystem ? i : i with { Title = " " }).ToList(),
                draft.Append(new MenuEntry(userId.ToString("B").ToUpperInvariant(), "Duplicate ID")).ToList()
            })
            {
                var rejected = false;
                try { settings.Save(invalid); }
                catch (InvalidDataException) { rejected = true; }
                Check(rejected && settings.Load().SequenceEqual(draft), "Invalid edits must preserve the last saved menu.");
            }
            settings.Save(initialMenu);
            Check(settings.Load().SequenceEqual(initialMenu), "Deleting a user item must persist without deleting system actions.");
            // AI Agent Generated(for Enrico): validate named profile snapshots, overwrites, renaming and deletion.
            var profileStore = new ProfileSettings(Path.Combine(menuDirectory, "profiles.json"));
            Check(profileStore.Load().Count == 0, "First launch must have no saved profiles.");
            var profile = new SettingsProfile(Guid.NewGuid(), "Desk", DateTimeOffset.UtcNow, draft.ToList());
            profileStore.Save([profile]);
            Check(profileStore.Load()[0].Items.SequenceEqual(draft), "Profiles must preserve menu GUIDs, order, labels and visibility.");
            try
            {
                profileStore.Save([profile, profile with { Id = Guid.NewGuid(), Name = " DESK " }]);
                throw new Exception("Duplicate profile names must be rejected.");
            }
            catch (InvalidDataException) { }
            Check(profileStore.Load().Count == 1, "Invalid profile saves must preserve stored data.");
            profile = profile with { Name = "Travel", Items = initialMenu.ToList() };
            profileStore.Save([profile]);
            Check(profileStore.Load()[0].Id == profile.Id && profileStore.Load()[0].Name == "Travel" &&
                profileStore.Load()[0].Items.SequenceEqual(initialMenu), "Rename and overwrite must retain profile identity.");
            profileStore.Save([]);
            Check(profileStore.Load().Count == 0 && settings.Load().SequenceEqual(initialMenu), "Deleting a profile must leave current settings intact.");
            // AI Agent Generated(for Enrico): individual profile files must survive list operations and deduplicate by location.
            var catalog = new ProfileCatalog(menuDirectory);
            // AI Agent Generated(for Enrico): honor the user's chosen Save As folder and filename.
            var chosenFile = Path.Combine(menuDirectory, "Chosen folder", "My menu profile.json");
            var index = catalog.Create(catalog.Load(), "Portable", chosenFile);
            var reference = index.Profiles.Single();
            // AI Agent Generated(for Enrico): new profiles contain no user items from another profile.
            Check(catalog.Read(reference).Items.SequenceEqual(MenuEntry.Defaults()), "New profiles must start with their own system-only menu.");
            catalog.Update(reference, draft);
            Check(index.ActiveId == reference.Id && File.Exists(reference.FilePath), "Creation must save a portable file and active selection.");
            Check(reference.FilePath == chosenFile, "Profile creation must honor the selected filename and location.");
            var collisionRejected = false;
            try { catalog.Create(index, "Other", chosenFile); }
            catch (InvalidDataException) { collisionRejected = true; }
            Check(collisionRejected && catalog.Read(reference).Items.SequenceEqual(draft), "Save As must not silently overwrite an already registered profile.");
            var repeated = catalog.Import(index, Path.Combine(Path.GetDirectoryName(reference.FilePath)!, ".", Path.GetFileName(reference.FilePath)), out var added);
            Check(!added && repeated.Profiles.Count == 1, "Equivalent file locations must not add duplicate rows.");
            repeated = catalog.Import(index, reference.FilePath.ToUpperInvariant(), out added);
            Check(!added && repeated.Profiles.Count == 1, "Windows path casing must not add duplicate rows.");
            var external = Path.Combine(menuDirectory, "external.json");
            File.Copy(reference.FilePath, external);
            index = catalog.Import(index, external, out added);
            Check(added && index.Profiles.Count == 2 && index.ActiveId == reference.Id, "Importing a new location must not change the active profile.");
            index = index with { Profiles = index.Profiles.AsEnumerable().Reverse().ToList() };
            catalog.Save(index);
            Check(catalog.Load().Profiles.SequenceEqual(index.Profiles) && catalog.Load().ActiveId == reference.Id, "Order and active profile must persist independently.");
            catalog.Update(reference, initialMenu);
            Check(catalog.Read(reference).Items.SequenceEqual(initialMenu), "Save/Update must write the referenced file.");
            // AI Agent Generated(for Enrico): renaming must update both disk and list without changing selection, order or menu.
            var originalIds = index.Profiles.Select(p => p.Id).ToArray();
            var originalDocumentId = catalog.Read(reference).Id;
            index = catalog.Rename(index, reference, "Renamed portable");
            var renamedReference = index.Profiles.Single(p => p.Id == reference.Id);
            Check(renamedReference.Name == "Renamed portable" && catalog.Load().Profiles.Single(p => p.Id == reference.Id).Name == "Renamed portable"
                && catalog.Read(reference).Name == "Renamed portable", "Renaming must persist the profile's name in its document and index.");
            Check(index.ActiveId == reference.Id && index.Profiles.Select(p => p.Id).SequenceEqual(originalIds)
                && renamedReference.FilePath == reference.FilePath && catalog.Read(reference).Id == originalDocumentId
                && catalog.Read(reference).Items.SequenceEqual(initialMenu), "Renaming must preserve active selection, order, path, GUIDs and menu.");
            var blankRejected = false;
            try { catalog.Rename(index, renamedReference, " "); }
            catch (InvalidDataException) { blankRejected = true; }
            Check(blankRejected && catalog.Read(reference).Name == "Renamed portable", "Invalid names must not change saved profile files.");
            // AI Agent Generated(for Enrico): profile switching must provide different menu contents without cross-profile edits.
            var secondFile = Path.Combine(menuDirectory, "Second profile.json");
            var secondIndex = catalog.Create(index, "Second", secondFile);
            var secondReference = secondIndex.Profiles.Single(p => p.FilePath == secondFile);
            Check(catalog.Read(secondReference).Items.All(i => i.IsSystem), "A second profile must not inherit user items from the first.");
            catalog.Update(secondReference, draft);
            Check(catalog.Read(secondReference).Items.SequenceEqual(draft) && catalog.Read(reference).Items.SequenceEqual(initialMenu),
                "Editing one profile must not change another profile's menu.");
            catalog.Save(index);
            File.Delete(external);
            Check(catalog.Error(index.Profiles[0]) is not null && catalog.Load().Profiles.Count == 2, "Missing files must remain listed with diagnostics.");
            File.WriteAllText(external, "not json");
            Check(catalog.Error(index.Profiles[0]) is not null, "Malformed files must produce per-row diagnostics.");
            // AI Agent Generated(for Enrico): invalid and absent per-profile menus must report their own reason without modifying other profiles.
            File.WriteAllText(external, System.Text.Json.JsonSerializer.Serialize(new SettingsProfile(Guid.NewGuid(), "Broken menu", DateTimeOffset.UtcNow, null!)));
            Check(catalog.Error(index.Profiles[0])?.Contains("menu items could not be loaded") == true,
                "Missing menu contents must produce a clear profile-menu error.");
            File.WriteAllText(external, System.Text.Json.JsonSerializer.Serialize(new SettingsProfile(Guid.NewGuid(), "Broken menu", DateTimeOffset.UtcNow, [])));
            Check(catalog.Error(index.Profiles[0])?.Contains("menu items could not be loaded") == true,
                "Invalid menu contents must produce a clear profile-menu error.");
            Check(catalog.Read(reference).Items.SequenceEqual(initialMenu), "Another profile's load failure must not alter a valid profile's menu.");
            // AI Agent Generated(for Enrico): tolerate Test.json's obsolete system children without losing valid user hierarchies.
            var forbiddenMenu = MenuEntry.Defaults();
            forbiddenMenu[0] = forbiddenMenu[0] with { Children = [new MenuEntry(Guid.NewGuid().ToString(), "Legacy system child", ParentId: "refresh")] };
            forbiddenMenu[1] = forbiddenMenu[1] with { Children = [new MenuEntry(Guid.NewGuid().ToString(), "Legacy shared child", ParentId: "shared")] };
            forbiddenMenu.AddRange(MenuEntry.CopyTree(tree.Where(i => !i.IsSystem)));
            File.WriteAllText(external, System.Text.Json.JsonSerializer.Serialize(new SettingsProfile(Guid.NewGuid(), "Work", DateTimeOffset.UtcNow, forbiddenMenu)));
            var failedReference = index.Profiles[0];
            catalog.Save(index with { ActiveId = failedReference.Id });
            var originalFileText = File.ReadAllText(external);
            var startupLoad = catalog.LoadCurrent();
            Check(startupLoad.Error is null && startupLoad.Profile is not null && startupLoad.Reference?.Id == failedReference.Id,
                "Profiles with obsolete system children must load successfully.");
            Check(startupLoad.Profile!.Items.Where(i => i.IsSystem).All(i => i.Children is null)
                && MenuEntry.SameTree(startupLoad.Profile.Items.Where(i => !i.IsSystem).ToList(), tree.Where(i => !i.IsSystem).ToList()),
                "Loading must discard only system children while preserving user menu IDs and hierarchy.");
            Check(File.ReadAllText(external) == originalFileText, "Reading a repaired profile must not rewrite the user's file.");
            catalog.Update(failedReference, startupLoad.Profile.Items);
            var repairedFile = System.Text.Json.JsonSerializer.Deserialize<SettingsProfile>(File.ReadAllText(external))!;
            Check(repairedFile.Items.Where(i => i.IsSystem).All(i => i.Children is null), "The next explicit save must remove ignored system children from disk.");
            File.WriteAllText(external, "not json");
            var startupFailure = catalog.LoadCurrent();
            Check(startupFailure.Profile is null && startupFailure.Error is not null,
                "Other malformed profile data must still produce recoverable startup diagnostics.");
            Check(catalog.Load().Profiles.Count == 2, "A startup failure must preserve the list of alternative profiles.");
            catalog.Save(index with { ActiveId = reference.Id });
            var recoveredStartup = catalog.LoadCurrent();
            Check(recoveredStartup.Error is null && recoveredStartup.Profile is not null &&
                recoveredStartup.Profile.Items.SequenceEqual(initialMenu), "Choosing a valid alternative must recover from an invalid active profile.");
            File.Delete(external);
            catalog.Save(index with { ActiveId = failedReference.Id });
            Check(catalog.LoadCurrent().Error is not null, "A missing active file must also produce recoverable startup diagnostics.");
            catalog.Save(index);
            var invalidImport = false;
            var badPath = Path.Combine(menuDirectory, "bad-profile.json");
            File.WriteAllText(badPath, "{}");
            try { catalog.Import(index, badPath, out _); }
            catch (InvalidDataException) { invalidImport = true; }
            Check(invalidImport && catalog.Load().Profiles.Count == 2, "Invalid imports must not change the catalog.");
            catalog.Save(new ProfileIndex([], null));
            Check(File.Exists(reference.FilePath), "Removing profile references must not delete portable files.");
            // AI Agent Generated(for Enrico): preserve old snapshots during one-time conversion into individual files.
            var migrationDirectory = Path.Combine(menuDirectory, "migration");
            var oldStore = new ProfileSettings(Path.Combine(migrationDirectory, "profiles.json"));
            oldStore.Save([profile]);
            var migratedCatalog = new ProfileCatalog(migrationDirectory);
            var migrated = migratedCatalog.Load();
            Check(migrated.Profiles.Count == 1 && migratedCatalog.Read(migrated.Profiles[0]).Items.SequenceEqual(profile.Items)
                && oldStore.Load().Count == 1, "Migration must create portable files while preserving the original snapshots.");
        }
        finally
        {
            if (Directory.Exists(menuDirectory)) Directory.Delete(menuDirectory, true);
        }

        // AI Agent Generated(for Enrico): check title updates, independent windows and adaptive grid sizing.
        var tile = new WindowTile(Window(10));
        // AI Agent Generated(for Enrico): mappings are detached memory-only selections isolated by live window and profile.
        var mappingProfile = Guid.NewGuid();
        var otherMappingProfile = Guid.NewGuid();
        // AI Agent Generated(for Enrico): the mapping indicator follows active profile selection and committed mappings.
        tile.SetMappingProfile(mappingProfile);
        Check(!tile.HasMenuMapping, "An unmapped window must use its normal kebab border.");
        var selection = new HashSet<string> { "main-target", "child-target" };
        tile.SetMenuMappings(mappingProfile, selection);
        Check(tile.HasMenuMapping, "Saving a non-empty mapping must activate the kebab indicator.");
        tile.SetMappingProfile(otherMappingProfile);
        Check(!tile.HasMenuMapping, "Mappings in another profile must not color the active profile's kebab button.");
        tile.SetMappingProfile(mappingProfile);
        Check(tile.HasMenuMapping, "Switching back to a mapped profile must restore its indicator.");
        selection.Clear();
        Check(tile.GetMenuMappings(mappingProfile).SetEquals(new[] { "main-target", "child-target" }), "Saving a mapping must copy both menu and sub-menu selections.");
        var unsavedSelection = tile.GetMenuMappings(mappingProfile);
        unsavedSelection.Clear();
        Check(tile.HasMenuMapping, "Unsaved checkbox changes must not change the committed mapping indicator.");
        Check(tile.GetMenuMappings(mappingProfile).Count == 2, "Canceling an edited selection must preserve committed mappings.");
        Check(tile.GetMenuMappings(otherMappingProfile).Count == 0 && new WindowTile(Window(20)).GetMenuMappings(mappingProfile).Count == 0,
            "Different windows and profiles must not share mapping selections.");
        tile.SetMenuMappings(mappingProfile, []);
        Check(!tile.HasMenuMapping, "Removing all associations must restore the normal kebab border.");
        Check(tile.GetMenuMappings(mappingProfile).Count == 0, "Saving an empty selection must unmap all targets.");
        // AI Agent Generated(for Enrico): labels are memory-only profile-specific tile captions independent of mapping selection.
        tile.SetMenuMappings(mappingProfile, [], "  Build tools  ");
        Check(tile.OptionalLabel == "Build tools" && tile.HasOptionalLabel && !tile.HasMenuMapping,
            "An optional label must appear for the active profile without creating a mapping association.");
        tile.SetMappingProfile(otherMappingProfile);
        Check(!tile.HasOptionalLabel && tile.OptionalLabel == string.Empty, "Another profile must not inherit the window label.");
        tile.SetMappingProfile(mappingProfile);
        Check(tile.OptionalLabel == "Build tools", "Returning to the profile must restore its memory-only label.");
        Check(new WindowTile(Window(20)).GetOptionalLabel(mappingProfile) == string.Empty, "Different windows must not share labels.");
        tile.SetMenuMappings(mappingProfile, [], " ");
        Check(!tile.HasOptionalLabel, "Saving an empty label must hide the tile's optional caption.");
        // AI Agent Generated(for Enrico): removing mapped targets clears stale indicators while preserving other profile data and labels.
        tile.SetMenuMappings(mappingProfile, ["existing", "deleted"], "Keep label");
        tile.SetMenuMappings(otherMappingProfile, ["other-profile-target"]);
        tile.InvalidateMenuMappings(mappingProfile, new HashSet<string> { "existing" });
        Check(tile.HasMenuMapping && tile.GetMenuMappings(mappingProfile).SetEquals(new[] { "existing" }),
            "Deleting one mapped target must preserve the remaining valid association.");
        tile.InvalidateMenuMappings(mappingProfile, new HashSet<string>());
        Check(!tile.HasMenuMapping && tile.GetMenuMappings(mappingProfile).Count == 0 && tile.OptionalLabel == "Keep label"
            && tile.GetMenuMappings(otherMappingProfile).Count == 1, "Deleting all targets must clear the kebab indicator without erasing labels or other profiles.");
        var changed = new List<string?>();
        tile.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        tile.UpdateWindow(Window(10, title: "Renamed document"));
        Check(tile.Title == "Renamed document" && tile.Handle == 10, "Renaming must retain the preview handle.");
        Check(changed.Contains(nameof(WindowTile.Title)) && !changed.Contains(nameof(WindowTile.Handle)), "Title changes must not recreate previews.");
        Check(OverviewLayout.ColumnsForWidth(280) == 1 && OverviewLayout.ColumnsForWidth(1024) == 4
            && OverviewLayout.ColumnsForWidth(2560) == 10, "Columns must adapt to narrow, ordinary and EDGE widths.");
        Check(OverviewLayout.ColumnsForWidth(0) == 1 && OverviewLayout.ColumnsForWidth(double.NaN) == 1
            && OverviewLayout.ColumnsForWidth(10000) == 12, "Unmeasured and very wide layouts must remain valid.");

        // AI Agent Generated(for Enrico): validate taskbar eligibility, MRU history and handle reuse.
        Check(TaskbarWindowPolicy.IsEligible(true, false, false, false, 0, false), "Ordinary and minimized visible application windows must qualify.");
        Check(!TaskbarWindowPolicy.IsEligible(false, false, false, false, 0, false), "Hidden windows must not qualify.");
        Check(!TaskbarWindowPolicy.IsEligible(true, true, false, false, 0, false), "Cloaked windows must not qualify.");
        Check(!TaskbarWindowPolicy.IsEligible(true, false, true, false, 0, false), "Shell windows must not qualify.");
        Check(!TaskbarWindowPolicy.IsEligible(true, false, false, true, 0, false), "The switcher must not list itself.");
        Check(!TaskbarWindowPolicy.IsEligible(true, false, false, false, 0x80, false), "Tool windows must not qualify.");
        Check(!TaskbarWindowPolicy.IsEligible(true, false, false, false, 0, true), "Owned helper windows must not qualify.");
        Check(TaskbarWindowPolicy.IsEligible(true, false, false, false, 0x40000, true), "Explicit application windows must qualify even with an owner.");
        Check(!TaskbarWindowPolicy.IsEligible(true, false, false, false, 0x08000000, false), "Background non-activating surfaces must not qualify.");
        var recency = new WindowRecency();
        var initial = new[] { Window(10), Window(20), Window(30) };
        Check(recency.Order(initial).Select(w => w.Handle).SequenceEqual(new nint[] { 10, 20, 30 }), "Startup must preserve initial Z order.");
        recency.Record(30, 1);
        recency.Record(20, 1);
        Check(recency.Order(initial).Select(w => w.Handle).SequenceEqual(new nint[] { 20, 30, 10 }), "Most recent activation must sort first independently of titles.");
        recency.Order([]);
        Check(recency.Order(initial).Select(w => w.Handle).SequenceEqual(new nint[] { 10, 20, 30 }), "Closed windows must lose their stale history.");
        recency.Record(30, 9);
        Check(recency.Order(initial)[0].Handle == 10, "Reused handles in another process must not inherit recency.");

        var service = new FakeService { Snapshot = [Window(10), Window(20), Window(40, 2, "terminal")] };
        // AI Agent Generated(for Enrico): filtering preserves all live tiles while showing only current-profile mappings.
        var filterService = new FakeService { Snapshot = [Window(101), Window(102), Window(103), Window(104)] };
        var filtered = new AppSwitcherViewModel(filterService);
        await filtered.RefreshAsync();
        var filterProfile = Guid.NewGuid();
        var filterParent = Guid.NewGuid().ToString();
        var filterChild = Guid.NewGuid().ToString();
        var filterOtherChild = Guid.NewGuid().ToString();
        var filterMenu = MenuEntry.Defaults();
        filterMenu.Add(new MenuEntry(filterParent, "Work", Children: [new MenuEntry(filterChild, "Editor", ParentId: filterParent),
            new MenuEntry(filterOtherChild, "Other editor", ParentId: filterParent)]));
        filtered.ConfigureMenu(filterProfile, filterMenu);
        filtered.Windows[0].SetMenuMappings(filterProfile, [filterParent]);
        filtered.Windows[1].SetMenuMappings(filterProfile, [filterChild]);
        filtered.Windows[2].SetMenuMappings(filterProfile, ["shared"]);
        filtered.Windows[3].SetMenuMappings(filterProfile, [filterParent, filterChild, filterOtherChild]);
        // AI Agent Generated(for Enrico): sidebar counts use the full live set and match each menu's filtering rules.
        Check(filtered.CountWindowsForMenu("refresh") == 4 && filtered.CountWindowsForMenu("shared") == 2
            && filtered.CountWindowsForMenu(filterParent) == 2 && filtered.CountWindowsForMenu(filterChild) == 2,
            "Counts must include default windows, Shared rules and deduplicated parent/child associations.");
        var preservedTile = filtered.Windows[1];
        filtered.SelectMenu("shared");
        Check(filtered.VisibleWindows.Select(t => t.Handle).SequenceEqual(new nint[] { 103, 104 }) && filtered.Windows.Count == 4,
            "Shared must include explicit Shared mappings or two or more associations, excluding single-target windows.");
        filtered.SelectMenu(filterParent);
        Check(filtered.VisibleWindows.Select(t => t.Handle).SequenceEqual(new nint[] { 101, 102, 104 }), "Parent filters must include their own and their child mappings.");
        filtered.SelectMenu(filterChild);
        Check(filtered.CountWindowsForMenu("refresh") == 4 && filtered.CountWindowsForMenu(filterParent) == 2,
            "Selecting a filter must not reduce the counts of other menu buttons.");
        Check(filtered.VisibleWindows.Count == 2 && ReferenceEquals(filtered.VisibleWindows[0], preservedTile), "Child filters must show only that child's mapped windows.");
        await filtered.RefreshAsync();
        Check(filtered.VisibleWindows.Count == 2 && ReferenceEquals(filtered.VisibleWindows[0], preservedTile), "Automatic refresh must preserve the selected filter and memory mappings.");
        preservedTile.SetMenuMappings(filterProfile, []);
        Check(filtered.CountWindowsForMenu(filterChild) == 1 && filtered.CountWindowsForMenu(filterParent) == 2,
            "Counts must update when a window's associations are removed.");
        Check(filtered.VisibleWindows.Count == 1 && filtered.VisibleWindows[0].Handle == 104 && filtered.Windows.Count == 4,
            "Clearing mappings must remove only the unmapped tile without destroying it.");
        filtered.SelectMenu("refresh");
        Check(filtered.VisibleWindows.Count == 4 && filtered.CurrentMenuFilter == "refresh", "Refresh windows must restore every default tile.");
        filtered.ConfigureMenu(Guid.NewGuid(), filterMenu);
        Check(filtered.CountWindowsForMenu(filterParent) == 0 && filtered.CountWindowsForMenu("shared") == 0,
            "Menu counts must be isolated to the active profile.");
        filtered.SelectMenu("shared");
        Check(filtered.VisibleWindows.Count == 0, "Shared must not include mappings belonging to a different profile.");
        filtered.ConfigureMenu(filterProfile, filterMenu);
        Check(filtered.VisibleWindows.Count == 4, "Switching profiles must reset the previous filter.");
        filtered.SelectMenu("shared");
        Check(filtered.VisibleWindows.Count == 2, "Returning to a profile must restore its remaining memory-only mappings.");
        // AI Agent Generated(for Enrico): a sub-menu's automatically selected parent must not make the window Shared.
        var multiMapped = filtered.Windows.Single(t => t.Handle == 104);
        multiMapped.SetMenuMappings(filterProfile, [filterParent, filterChild]);
        Check(filtered.CountWindowsForMenu(filterParent) == 2 && filtered.CountWindowsForMenu(filterChild) == 1,
            "Parent and child counts must independently reflect each window tile's ticked associations.");
        Check(filtered.VisibleWindows.Count == 1 && filtered.VisibleWindows[0].Handle == 103
            && filtered.CountWindowsForMenu("shared") == 1,
            "A single sub-menu plus its implied parent must not qualify as Shared.");
        multiMapped.SetMenuMappings(filterProfile, [filterParent, filterChild, filterOtherChild]);
        Check(filtered.VisibleWindows.Count == 2, "Two actual sub-menu destinations must qualify as Shared.");
        Check(filtered.CountWindowsForMenu(filterParent) == 2 && filtered.CountWindowsForMenu(filterChild) == 1
            && filtered.CountWindowsForMenu(filterOtherChild) == 1,
            "A window associated with two sub-menus must count once for its checked parent and once for each checked child.");
        multiMapped.SetMenuMappings(filterProfile, [filterParent]);
        Check(filtered.VisibleWindows.Count == 1, "A parent-only mapping is one destination and must not qualify as Shared.");
        Check(filtered.CountWindowsForMenu(filterParent) == 2, "Parent-only checkbox associations must count for the parent menu.");
        multiMapped.SetMenuMappings(filterProfile, ["shared"]);
        Check(filtered.VisibleWindows.Count == 2, "An explicit Shared selection must continue to qualify on its own.");
        // AI Agent Generated(for Enrico): reconfiguring after profile menu deletion must invalidate mappings on every live tile.
        multiMapped.SetMappingProfile(filterProfile);
        multiMapped.SetMenuMappings(filterProfile, [filterParent, filterChild]);
        filtered.ConfigureMenu(filterProfile, MenuEntry.Defaults());
        Check(!multiMapped.HasMenuMapping && multiMapped.GetMenuMappings(filterProfile).Count == 0,
            "Removing a parent and its children must clear all stale mapping IDs from live tiles.");
        var vm = new AppSwitcherViewModel(service);
        // AI Agent Generated(for Enrico): verify heading text and change notifications across activation, rename and removal.
        Check(vm.OverviewHeading == "WINDOW OVERVIEW", "An unassigned profile must use the default overview heading.");
        var headingNotifications = 0;
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.OverviewHeading)) headingNotifications++; };
        vm.SetActiveProfileName("Desk");
        Check(vm.OverviewHeading == "WINDOW OVERVIEW (Profile : Desk)" && headingNotifications == 1, "Activating a profile must update the overview heading.");
        vm.SetActiveProfileName("Desk");
        vm.SetActiveProfileName("Renamed desk");
        Check(vm.OverviewHeading == "WINDOW OVERVIEW (Profile : Renamed desk)" && headingNotifications == 2, "Renaming must update the heading without redundant notifications.");
        vm.SetActiveProfileName(null);
        Check(vm.OverviewHeading == "WINDOW OVERVIEW", "Clearing active selection must reset the overview heading.");
        // AI Agent Generated(for Enrico): ensure modal suppression notifies preview bindings and can be restored.
        var previewNotifications = 0;
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(vm.PreviewsEnabled)) previewNotifications++; };
        vm.PreviewsEnabled = false;
        Check(!vm.PreviewsEnabled && previewNotifications == 1, "Opening a modal must disable preview rendering.");
        vm.PreviewsEnabled = false;
        vm.PreviewsEnabled = true;
        Check(vm.PreviewsEnabled && previewNotifications == 2, "Closing a modal must restore previews without redundant notifications.");
        await vm.RefreshAsync();
        Check(vm.Windows.Count == 3 && vm.WindowCountText == "3 windows", "Every window must have a separate tile and total count.");
        var retained = vm.Windows[0];
        vm.ActivateCommand.Execute(retained);
        await vm.RefreshAsync();
        Check(ReferenceEquals(retained, vm.Windows[0]), "Unchanged refresh must preserve tile identity.");
        vm.ActivateCommand.Execute(retained);
        var second = vm.Windows[1];
        vm.ActivateCommand.Execute(second);
        Check(service.Activated.SequenceEqual(new nint[] { 10, 10, 20 }), "Repeated taps must always activate that exact window.");
        Check(!retained.IsSelected && second.IsSelected && ReferenceEquals(vm.Windows[0], second), "The activated tile must be highlighted and move immediately to the first position.");
        Check(service.IconCalls == 2, "Windows in the same process must share an icon request.");
        var removed = second;
        service.Snapshot = [Window(50, 3, "browser"), Window(10, title: "Renamed document")];
        await vm.RefreshAsync();
        Check(vm.Windows.Count == 2 && ReferenceEquals(vm.Windows[0], retained), "Refresh must reconcile removals while retaining recency ordering.");
        Check(retained.Title == "Renamed document" && retained.Handle == 10, "A renamed tile must keep its identity and preview.");
        var activations = service.Activated.Count;
        vm.ActivateCommand.Execute(removed);
        vm.ActivateCommand.Execute(null);
        Check(service.Activated.Count == activations, "Stale and null tiles must not request activation.");
        service.ActivationSucceeds = false;
        vm.ActivateCommand.Execute(retained);
        Check(!retained.IsSelected && vm.StatusMessage.Contains("could not activate"), "Blocked activation must report failure and avoid a success highlight.");
        service.ActivationSucceeds = true;
        vm.ActivateCommand.Execute(retained);
        Check(retained.IsSelected && !vm.StatusMessage.Contains("could not activate"), "Successful activation must recover the status message.");
        service.Snapshot = [Window(10, 4, "replacement")];
        await vm.RefreshAsync();
        Check(!ReferenceEquals(retained, vm.Windows[0]) && vm.Windows[0].Window.ProcessId == 4,
            "A reused handle owned by a different process must create a new tile.");
        service.Throw = true;
        await vm.RefreshAsync();
        Check(vm.Windows.Count == 1, "Failed enumeration must retain existing tiles.");
        service.Throw = false;
        service.Gate = new TaskCompletionSource<IReadOnlyList<WindowInfo>>();
        var enumerationCount = service.EnumerationCalls;
        var first = vm.RefreshAsync();
        await vm.RefreshAsync();
        service.Gate.SetResult([]);
        await first;
        Check(service.EnumerationCalls == enumerationCount + 1, "Concurrent refresh requests must not overlap enumeration.");
        Check(vm.Windows.Count == 0 && vm.WindowCountText == "0 windows", "Closing all windows must clear their tiles and count.");
        service.Gate = null;
        service.Snapshot = [Window(60)];
        await vm.RefreshAsync();
        Check(vm.Windows.Count == 1 && vm.WindowCountText == "1 window", "Refresh must recover after errors and concurrent requests.");
        Console.WriteLine("PASS: taskbar filtering, MRU ordering, individual tiles, exact-window activation, title updates, adaptive layout, icon sharing, stale handles, failures and concurrent refresh.");
    }

    private sealed class FakeService : IWindowService
    {
        // AI Agent Generated(for Enrico): simulate changing windows and transient enumeration failures.
        public IReadOnlyList<WindowInfo> Snapshot { get; set; } = [];
        public List<nint> Activated { get; } = [];
        public int IconCalls { get; private set; }
        public int EnumerationCalls { get; private set; }
        public bool ActivationSucceeds { get; set; } = true;
        private readonly WindowRecency _recency = new();
        public bool Throw { get; set; }
        public TaskCompletionSource<IReadOnlyList<WindowInfo>>? Gate { get; set; }
        public IReadOnlyList<WindowInfo> GetWindows()
        {
            // AI Agent Generated(for Enrico): block enumeration when testing overlapping calls.
            EnumerationCalls++;
            if (Throw) throw new InvalidOperationException("Simulated process race.");
            return _recency.Order(Gate?.Task.GetAwaiter().GetResult() ?? Snapshot);
        }
        public bool Activate(WindowInfo window)
        {
            // AI Agent Generated(for Enrico): record which native window was requested.
            Activated.Add(window.Handle);
            if (ActivationSucceeds) _recency.Record(window.Handle, window.ProcessId);
            return ActivationSucceeds;
        }
        public Task<byte[]?> GetIconAsync(WindowInfo window)
        {
            // AI Agent Generated(for Enrico): count icon loads without loading a Windows decoder.
            IconCalls++;
            return Task.FromResult<byte[]?>(null);
        }
        public void StartTracking()
        {
            // AI Agent Generated(for Enrico): native hook installation is outside the logic-only harness.
        }
        public void StopTracking()
        {
            // AI Agent Generated(for Enrico): native hook cleanup is outside the logic-only harness.
        }
    }
}

// AI Agent Generated(for Enrico): minimal UI type substitutes; these do not validate MAUI rendering.
public sealed class ImageSource
{
    public static ImageSource FromStream(Func<Stream> stream)
    {
        // AI Agent Generated(for Enrico): stand in for the MAUI stream image factory.
        return new ImageSource();
    }
}

public sealed class Command : ICommand
{
    private readonly Action _action;
    public Command(Action action)
    {
        // AI Agent Generated(for Enrico): match the production command constructor.
        _action = action;
    }
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? parameter)
    {
        // AI Agent Generated(for Enrico): allow regression command execution.
        return true;
    }
    public void Execute(object? parameter)
    {
        // AI Agent Generated(for Enrico): dispatch the production command delegate.
        _action();
    }
}

public sealed class Command<T> : ICommand
{
    private readonly Action<T> _action;
    public Command(Action<T> action)
    {
        // AI Agent Generated(for Enrico): match the typed MAUI command constructor.
        _action = action;
    }
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? parameter)
    {
        // AI Agent Generated(for Enrico): accept only matching typed parameters.
        return parameter is T;
    }
    public void Execute(object? parameter)
    {
        // AI Agent Generated(for Enrico): execute the actual view-model activation delegate.
        if (parameter is T value) _action(value);
    }
}
