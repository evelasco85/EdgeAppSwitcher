using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using EdgeAppSwitcher.Models;
using EdgeAppSwitcher.Services;
namespace EdgeAppSwitcher.ViewModels;

public sealed class AppSwitcherViewModel : INotifyPropertyChanged
{
    private readonly IWindowService _windows;
    // AI Agent Generated(for Enrico): share icon requests by process and serialize overview refreshes.
    private bool _refreshing;
    // AI Agent Generated(for Enrico): suppress native thumbnails while modal UI owns the overview window.
    private bool _previewsEnabled = true;
    public bool PreviewsEnabled
    {
        get => _previewsEnabled;
        set
        {
            // AI Agent Generated(for Enrico): notify every realized preview before showing or hiding modal UI.
            if (_previewsEnabled == value) return;
            _previewsEnabled = value;
            Notify();
        }
    }
    private readonly Dictionary<uint, Task<byte[]?>> _icons = [];
    private string _statusMessage = "Tap any preview to switch directly to that window";
    public ObservableCollection<WindowTile> Windows { get; } = [];
    // AI Agent Generated(for Enrico): filter a separate presentation collection without losing live tiles or their mappings.
    public ObservableCollection<WindowTile> VisibleWindows { get; } = [];
    private Guid? _filterProfile;
    private string? _filterMenu;
    private readonly Dictionary<string, HashSet<string>> _menuTargets = [];
    // AI Agent Generated(for Enrico): distinguish actual destinations from parent checkboxes implied by selected children.
    private readonly Dictionary<string, HashSet<string>> _menuChildren = [];
    private readonly Dictionary<string, string> _menuNames = [];
    public string WindowCountText => $"{VisibleWindows.Count} {(VisibleWindows.Count == 1 ? "window" : "windows")}";
    public string EmptyOverviewText => _filterMenu is null ? "Open an application. Its windows will appear automatically."
        : "No windows are mapped to this selection. Choose Refresh windows to show all windows.";
    public string CurrentMenuFilter => _filterMenu ?? "refresh";
    // AI Agent Generated(for Enrico): notify sidebar counts independently of its expansion layout.
    public event EventHandler? MenuCountsChanged;

    public int CountWindowsForMenu(string itemId)
    {
        // AI Agent Generated(for Enrico): ordinary items count each live tile once when that exact target is ticked.
        if (itemId == "refresh") return Windows.Count;
        if (itemId == "shared") return Windows.Count(tile => MatchesMenuFilter(tile, "shared"));
        if (_filterProfile is not Guid profile || !_menuTargets.ContainsKey(itemId)) return 0;
        return Windows.Count(tile => tile.GetMenuMappings(profile).Contains(itemId));
    }

    public void ConfigureMenu(Guid? profileId, List<MenuEntry> items)
    {
        // AI Agent Generated(for Enrico): reset filters on profile switches and remove targets that no longer exist.
        if (_filterProfile != profileId) _filterMenu = null;
        _filterProfile = profileId;
        _menuTargets.Clear();
        _menuChildren.Clear();
        _menuNames.Clear();
        foreach (var item in items)
        {
            _menuTargets[item.Id] = new[] { item.Id }.Concat((item.Children ?? []).Select(c => c.Id)).ToHashSet();
            if (item.Children?.Count > 0) _menuChildren[item.Id] = item.Children.Select(c => c.Id).ToHashSet();
            _menuNames[item.Id] = item.Title;
            foreach (var child in item.Children ?? [])
            {
                _menuTargets[child.Id] = [child.Id];
                _menuNames[child.Id] = $"{item.Title} > {child.Title}";
            }
        }
        // AI Agent Generated(for Enrico): deleted menu/sub-menu IDs must not leave stale orange mapping indicators.
        if (profileId is Guid id)
        {
            var validIds = _menuTargets.Keys.ToHashSet();
            foreach (var tile in Windows) tile.InvalidateMenuMappings(id, validIds);
        }
        if (_filterMenu is not null && !_menuTargets.ContainsKey(_filterMenu)) _filterMenu = null;
        ApplyMenuFilter();
    }

    public void SelectMenu(string? itemId)
    {
        // AI Agent Generated(for Enrico): Refresh restores all windows; other menu items select their mapped subset.
        _filterMenu = itemId is null or "refresh" ? null : itemId;
        ApplyMenuFilter();
        SetStatus(_filterMenu is null ? "Tap any preview to switch directly to that window" :
            $"Showing windows mapped to {_menuNames.GetValueOrDefault(_filterMenu, _filterMenu)}");
    }

    private void ApplyMenuFilter()
    {
        // AI Agent Generated(for Enrico): keep MRU order and tile identity while reconciling mapped subsets.
        var wanted = Windows.Where(tile => MatchesMenuFilter(tile, _filterMenu)).ToList();
        foreach (var old in VisibleWindows.Where(t => !wanted.Contains(t)).ToArray()) VisibleWindows.Remove(old);
        for (var i = 0; i < wanted.Count; i++)
        {
            var oldIndex = VisibleWindows.IndexOf(wanted[i]);
            if (oldIndex < 0) VisibleWindows.Insert(i, wanted[i]);
            else if (oldIndex != i) VisibleWindows.Move(oldIndex, i);
        }
        Notify(nameof(WindowCountText));
        Notify(nameof(EmptyOverviewText));
        Notify(nameof(CurrentMenuFilter));
        MenuCountsChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool MatchesMenuFilter(WindowTile tile, string? menuId)
    {
        // AI Agent Generated(for Enrico): count a selected child as one association without also counting its implied parent.
        if (menuId is null) return true;
        if (_filterProfile is not Guid profile) return false;
        var mapped = tile.GetMenuMappings(profile);
        if (menuId == "shared") return mapped.Contains("shared") || mapped.Count(id => _menuTargets.ContainsKey(id) &&
            (!_menuChildren.TryGetValue(id, out var children) || !mapped.Overlaps(children))) >= 2;
        return _menuTargets.TryGetValue(menuId, out var targets) && mapped.Overlaps(targets);
    }

    private void MappingChanged(object? sender, PropertyChangedEventArgs args)
    {
        // AI Agent Generated(for Enrico): saving or clearing mappings updates an active filter immediately.
        if (args.PropertyName == nameof(WindowTile.HasMenuMapping)) ApplyMenuFilter();
    }
    public string StatusMessage => _statusMessage;
    // AI Agent Generated(for Enrico): expose the exact active-profile caption through the page's existing binding context.
    private string? _activeProfileName;
    public string OverviewHeading => string.IsNullOrWhiteSpace(_activeProfileName)
        ? "WINDOW OVERVIEW" : $"WINDOW OVERVIEW (Profile : {_activeProfileName})";

    public void SetActiveProfileName(string? name)
    {
        // AI Agent Generated(for Enrico): update the heading only when profile identity text changes.
        if (_activeProfileName == name) return;
        _activeProfileName = name;
        Notify(nameof(OverviewHeading));
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public ICommand RefreshCommand { get; }
    public ICommand ActivateCommand { get; }

    public AppSwitcherViewModel(IWindowService windows)
    {
        // AI Agent Generated(for Enrico): bind overview actions to refresh and one specific window.
        _windows = windows;
        RefreshCommand = new Command(async () => await RefreshAsync());
        ActivateCommand = new Command<WindowTile>(Activate);
        Windows.CollectionChanged += (_, change) =>
        {
            // AI Agent Generated(for Enrico): observe mappings only for currently live windows.
            if (change.Action != System.Collections.Specialized.NotifyCollectionChangedAction.Move)
            {
                if (change.OldItems is not null) foreach (WindowTile tile in change.OldItems) tile.PropertyChanged -= MappingChanged;
                if (change.NewItems is not null) foreach (WindowTile tile in change.NewItems) tile.PropertyChanged += MappingChanged;
            }
            if (!_refreshing) ApplyMenuFilter();
        };
    }

    public void StartTracking()
    {
        // AI Agent Generated(for Enrico): begin observing activations from taskbar clicks and keyboard switching.
        _windows.StartTracking();
    }

    public void StopTracking()
    {
        // AI Agent Generated(for Enrico): release platform tracking with page/window lifetime.
        _windows.StopTracking();
    }
    public async Task RefreshAsync()
    {
        // AI Agent Generated(for Enrico): preserve tiles and previews across automatic title/lifetime changes.
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            var snapshot = await Task.Run(_windows.GetWindows);
            var identities = snapshot.Select(w => (w.Handle, w.ProcessId)).ToHashSet();
            foreach (var old in Windows.Where(t => !identities.Contains((t.Handle, t.Window.ProcessId))).ToArray())
                Windows.Remove(old);
            var activeProcesses = snapshot.Select(w => w.ProcessId).ToHashSet();
            foreach (var pid in _icons.Keys.Where(pid => !activeProcesses.Contains(pid)).ToArray()) _icons.Remove(pid);
            for (var index = 0; index < snapshot.Count; index++)
            {
                var incoming = snapshot[index];
                var tile = Windows.FirstOrDefault(t => t.Handle == incoming.Handle && t.Window.ProcessId == incoming.ProcessId);
                if (tile is null)
                {
                    tile = new WindowTile(incoming);
                    Windows.Insert(index, tile);
                    if (!_icons.TryGetValue(incoming.ProcessId, out var icon))
                    {
                        icon = _windows.GetIconAsync(incoming);
                        _icons[incoming.ProcessId] = icon;
                    }
                    _ = LoadIconAsync(tile, icon);
                }
                else
                {
                    tile.UpdateWindow(incoming);
                    var oldIndex = Windows.IndexOf(tile);
                    if (oldIndex != index) Windows.Move(oldIndex, index);
                }
            }
            ApplyMenuFilter();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Window refresh failed: {ex}");
            SetStatus("Could not refresh windows. Tap Refresh to try again.");
        }
        finally { _refreshing = false; }
    }

    private async Task LoadIconAsync(WindowTile tile, Task<byte[]?> icon)
    {
        // AI Agent Generated(for Enrico): reuse the process icon for every window without blocking enumeration.
        try
        {
            var bytes = await icon;
            if (bytes is not null) tile.Icon = ImageSource.FromStream(() => new MemoryStream(bytes, writable: false));
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Icon unavailable: {ex.Message}"); }
    }
    private void Activate(WindowTile? tile)
    {
        // AI Agent Generated(for Enrico): repeated taps always target this window, never cycle its process.
        if (tile is null || !Windows.Contains(tile)) return;
        if (!_windows.Activate(tile.Window))
        {
            SetStatus("Windows could not activate that window. It may have closed or activation was blocked.");
            return;
        }
        foreach (var item in Windows) item.IsSelected = ReferenceEquals(item, tile);
        var index = Windows.IndexOf(tile);
        if (index > 0) Windows.Move(index, 0);
        SetStatus("Tap any preview to switch directly to that window");
    }

    private void SetStatus(string message)
    {
        // AI Agent Generated(for Enrico): surface activation and refresh failures without closing the overview.
        _statusMessage = message;
        Notify(nameof(StatusMessage));
    }

    private void Notify([CallerMemberName] string? name = null)
    {
        // AI Agent Generated(for Enrico): publish header changes to the overview page.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
