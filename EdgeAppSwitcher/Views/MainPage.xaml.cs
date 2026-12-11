using EdgeAppSwitcher.ViewModels;
using EdgeAppSwitcher.Models;
using EdgeAppSwitcher.Services;
namespace EdgeAppSwitcher.Views;
public partial class MainPage : ContentPage
{
    private readonly AppSwitcherViewModel _vm;
    // AI Agent Generated(for Enrico): own refresh lifetime with the page.
    private readonly IDispatcherTimer _refreshTimer;
    // AI Agent Generated(for Enrico): clean up native tracking even if page disappearance is not raised on close.
    private Window? _trackedWindow;
    // AI Agent Generated(for Enrico): retain the committed menu separately from modal edits.
    private readonly MenuSettings _menuSettings = new(Path.Combine(FileSystem.AppDataDirectory, "menu.json"));
    private List<MenuEntry> _menuEntries = MenuEntry.Defaults();
    private bool _editorOpen;
    // AI Agent Generated(for Enrico): stop asynchronous dialog continuations from restoring native UI during shutdown.
    private bool _isClosing;
    // AI Agent Generated(for Enrico): apply active-profile mapping context to new tiles created by automatic refresh.
    private Guid? _activeMappingProfile;
    // AI Agent Generated(for Enrico): keep sidebar expansion stable across count updates, with new parents collapsed.
    private readonly HashSet<string> _expandedMenus = [];
    private readonly Dictionary<string, (Button Button, MenuEntry Item)> _menuButtons = [];
    // AI Agent Generated(for Enrico): this view-only preference starts unchecked and never changes saved profile visibility.
    private bool _hideUnusedMenuItems;
    private sealed record SidebarGroup(MenuEntry Item, Grid Row, VerticalStackLayout? Children, Button? Expand);
    private readonly List<SidebarGroup> _sidebarGroups = [];
    // AI Agent Generated(for Enrico): make the active profile authoritative and avoid repeated failure prompts.
    private readonly ProfileCatalog _profileCatalog = new(FileSystem.AppDataDirectory);
    private bool _profileStartupChecked;
    private bool _checkingProfile;
    private string? _profileFailure;
    private DateTimeOffset _lastProfileCheck;

    public MainPage(AppSwitcherViewModel vm)
    {
        // AI Agent Generated(for Enrico): dispatch automatic tracking on the UI thread.
        InitializeComponent();
        BindingContext = _vm = vm;
        _vm.MenuCountsChanged += (_, _) => UpdateMenuCounts();
        _vm.Windows.CollectionChanged += (_, change) =>
        {
            // AI Agent Generated(for Enrico): new window tiles immediately use the same mapping indicator scope as existing tiles.
            if (change.NewItems is null) return;
            foreach (WindowTile tile in change.NewItems) tile.SetMappingProfile(_activeMappingProfile);
        };
        // AI Agent Generated(for Enrico): start with safe system actions until the active profile is validated; never load another profile's cached menu.
        RenderMenu();
        // AI Agent Generated(for Enrico): wait for the native page root before attempting startup dialogs.
        Loaded += (_, _) => QueueStartupProfileCheck();
        _refreshTimer = Dispatcher.CreateTimer();
        _refreshTimer.Interval = TimeSpan.FromSeconds(2);
        // AI Agent Generated(for Enrico): detect active profile files disappearing during normal runtime.
        _refreshTimer.Tick += async (_, _) =>
        {
            await _vm.RefreshAsync();
            await CheckActiveProfileAsync();
        };
    }

    protected override async void OnAppearing()
    {
        // AI Agent Generated(for Enrico): refresh immediately and start tracking.
        base.OnAppearing();
        _vm.StartTracking();
        if (_trackedWindow != Window)
        {
            if (_trackedWindow is not null) _trackedWindow.Destroying -= WindowDestroying;
            _trackedWindow = Window;
            if (_trackedWindow is not null) _trackedWindow.Destroying += WindowDestroying;
        }
        await _vm.RefreshAsync();
        // AI Agent Generated(for Enrico): appearance may precede XamlRoot readiness; startup is queued after Loaded.
        if (IsLoaded) QueueStartupProfileCheck();
    }

    private void QueueStartupProfileCheck()
    {
        // AI Agent Generated(for Enrico): defer dialogs beyond the Loaded event and contain lifecycle exceptions.
        if (_profileStartupChecked) return;
        Dispatcher.Dispatch(async () =>
        {
            // AI Agent Generated(for Enrico): multiple appearance/load signals must not run startup twice.
            if (_profileStartupChecked || !IsLoaded) return;
            _profileStartupChecked = true;
            try { await CheckActiveProfileAsync(loadProfile: true); }
            catch (Exception ex) { ShowProfileRecovery(ex.Message); }
            finally { if (!_isClosing) _refreshTimer.Start(); }
        });
    }

    private void ShowProfileRecovery(string reason)
    {
        // AI Agent Generated(for Enrico): leave an actionable explanation on the working overview until a valid profile loads.
        ProfileRecoveryText.Text = "Profile or menu could not be loaded. " + reason;
        ToolTipProperties.SetText(ProfileRecoveryText, reason);
        ProfileRecoveryBanner.IsVisible = true;
        NavigationMenu.IsVisible = true;
    }

    private void RenderMenu()
    {
        // AI Agent Generated(for Enrico): expose profile-specific mapping filters in the vertically scrolling sidebar.
        _vm.ConfigureMenu(_activeMappingProfile, _menuEntries);
        MenuItems.Clear();
        _menuButtons.Clear();
        _sidebarGroups.Clear();
        // AI Agent Generated(for Enrico): keep hidden items editable without displaying them in the sidebar.
        foreach (var item in _menuEntries.Where(i => i.IsVisible))
        {
            var children = (item.Children ?? []).Where(c => c.IsVisible).ToList();
            var row = new Grid { ColumnSpacing = 6,
                ColumnDefinitions = { new(GridLength.Star), new(children.Count > 0 ? new GridLength(48) : new GridLength(0)) } };
            row.Add(CreateMenuFilterButton(item, false));
            MenuItems.Add(row);
            if (children.Count == 0)
            {
                _sidebarGroups.Add(new(item, row, null, null));
                continue;
            }
            var childList = new VerticalStackLayout { Spacing = 8, IsVisible = _expandedMenus.Contains(item.Id) };
            foreach (var child in children) childList.Add(CreateMenuFilterButton(child, true));
            var expand = new Button { Text = childList.IsVisible ? "\u25BC" : "\u25B6", FontSize = 24, WidthRequest = 48,
                MinimumHeightRequest = 48, Padding = 0, BackgroundColor = Color.FromArgb("#3B414A"), TextColor = Colors.White };
            void UpdateDescription()
            {
                // AI Agent Generated(for Enrico): keep expansion controls accessible without changing the selected filter.
                var text = $"{(childList.IsVisible ? "Collapse" : "Expand")} {item.Title}";
                SemanticProperties.SetDescription(expand, text);
                ToolTipProperties.SetText(expand, text);
            }
            expand.Clicked += (_, _) =>
            {
                // AI Agent Generated(for Enrico): expanding a parent reveals sub-menu buttons without selecting or changing mappings.
                if (!_expandedMenus.Add(item.Id)) _expandedMenus.Remove(item.Id);
                UpdateMenuCounts();
                UpdateDescription();
            };
            UpdateDescription();
            row.Add(expand, 1);
            MenuItems.Add(childList);
            _sidebarGroups.Add(new(item, row, childList, expand));
        }
        UpdateMenuCounts();
    }

    private Button CreateMenuFilterButton(MenuEntry item, bool child)
    {
        // AI Agent Generated(for Enrico): selecting a sidebar item filters tiles without dropping their in-memory state.
        var button = new Button { Text = item.Title, MinimumHeightRequest = 64, FontSize = 12, Padding = new Thickness(6, 8), Margin = new Thickness(child ? 18 : 0, 0, 0, 0),
            BorderWidth = 2, BorderColor = _vm.CurrentMenuFilter == item.Id ? Color.FromArgb("#64D8FF") : Colors.Transparent };
        button.Clicked += async (_, _) =>
        {
            // AI Agent Generated(for Enrico): Refresh always restores the default overview and then re-enumerates windows.
            _vm.SelectMenu(item.Id);
            RenderMenu();
            if (item.Id == "refresh") await _vm.RefreshAsync();
        };
        ToolTipProperties.SetText(button, item.Id == "shared" ? "Show windows mapped to Shared or to two or more destinations; an implied parent is not an extra destination" :
            item.Id == "refresh" ? "Show all windows and refresh" :
            $"Show windows mapped to {item.Title}. Count is the number of window tiles with this item ticked, counting each window once.");
        _menuButtons[item.Id] = (button, item);
        return button;
    }

    private void UpdateMenuCounts()
    {
        // AI Agent Generated(for Enrico): refresh count text in place so polling and mapping edits do not collapse the menu.
        foreach (var (button, item) in _menuButtons.Values)
        {
            var count = _vm.CountWindowsForMenu(item.Id);
            button.Text = $"{item.Title}\nWindow Tiles Count: {count}";
            SemanticProperties.SetDescription(button, $"{item.Title}, Window Tiles Count: {count}");
            button.IsVisible = !_hideUnusedMenuItems || count > 0;
        }
        foreach (var group in _sidebarGroups)
        {
            // AI Agent Generated(for Enrico): hide zero-count rows live while retaining expansion choices and selected filters.
            group.Row.IsVisible = !_hideUnusedMenuItems || _vm.CountWindowsForMenu(group.Item.Id) > 0;
            if (group.Children is null || group.Expand is null) continue;
            var hasChildren = (group.Item.Children ?? []).Any(child => child.IsVisible &&
                (!_hideUnusedMenuItems || _vm.CountWindowsForMenu(child.Id) > 0));
            var expanded = _expandedMenus.Contains(group.Item.Id);
            group.Expand.IsVisible = hasChildren;
            group.Row.ColumnDefinitions[1].Width = new GridLength(hasChildren ? 48 : 0);
            group.Children.IsVisible = group.Row.IsVisible && hasChildren && expanded;
            group.Expand.Text = expanded ? "\u25BC" : "\u25B6";
            SemanticProperties.SetDescription(group.Expand, $"{(expanded ? "Collapse" : "Expand")} {group.Item.Title}");
        }
    }

    private async void OpenSettingsActions(object? sender, EventArgs args)
    {
        // AI Agent Generated(for Enrico): suppress previews beneath the Settings context menu and defer Profiles navigation until dismissal.
        if (_isClosing || _editorOpen || sender is not Button button) return;
        _editorOpen = true;
        _vm.PreviewsEnabled = false;
        var openProfiles = false;
        try
        {
#if WINDOWS
            openProfiles = await Platforms.Windows.WindowActionsMenu.ShowSettingsAsync(button, _hideUnusedMenuItems, value =>
            {
                // AI Agent Generated(for Enrico): filter sidebar presentation in memory only.
                _hideUnusedMenuItems = value;
                UpdateMenuCounts();
            });
#endif
        }
        catch (Exception ex) { await DisplayAlert("Settings options unavailable", ex.Message, "OK"); }
        finally
        {
            _editorOpen = false;
            _vm.PreviewsEnabled = !_isClosing;
        }
        if (openProfiles && !_isClosing) await ShowSettingsAsync();
    }

    private void UpdateOverviewLayout(object? sender, EventArgs args)
    {
        // AI Agent Generated(for Enrico): keep tiles responsive to the space remaining beside the menu.
        var columns = OverviewLayout.ColumnsForWidth(OverviewContent.Width + 28);
        if (OverviewGrid.Span != columns) OverviewGrid.Span = columns;
    }

    private async void OpenWindowActions(object? sender, EventArgs args)
    {
        // AI Agent Generated(for Enrico): keep DWM previews behind flyouts and modal mapping controls.
        if (_isClosing || _editorOpen || sender is not Button button || button.BindingContext is not WindowTile tile) return;
        _editorOpen = true;
        _vm.PreviewsEnabled = false;
        var chooseSettings = false;
        try
        {
#if WINDOWS
            if (!await Platforms.Windows.WindowActionsMenu.ShowAsync(button)) return;
            if (_isClosing) return;
#endif
            if (!_vm.Windows.Contains(tile)) throw new InvalidOperationException("This window has closed. Refresh the overview and choose an open window.");
            var current = _profileCatalog.LoadCurrent();
            if (current.Error is not null || current.Reference is null || current.Profile is null)
            {
                chooseSettings = await DisplayAlert("Choose a profile", (current.Error ?? "Create or activate a profile before mapping windows.") +
                    "\n\nOpen Settings to choose a valid profile?", "Open Settings", "Cancel");
            }
            else
            {
                var reference = current.Reference;
                // AI Agent Generated(for Enrico): reconcile externally deleted targets before presenting this window's checkbox draft.
                _menuEntries = MenuEntry.CopyTree(current.Profile.Items);
                RenderMenu();
                var mapping = new WindowMappingPage(tile.Title, reference.Name, current.Profile.Items,
                    tile.GetMenuMappings(reference.Id), tile.GetOptionalLabel(reference.Id), (selected, optionalLabel) =>
                    {
                        // AI Agent Generated(for Enrico): memory-only state belongs to this live tile and this profile, never the profile file.
                        if (!_vm.Windows.Contains(tile)) throw new InvalidOperationException("The window closed while you were editing. Its mapping cannot be saved.");
                        tile.SetMenuMappings(reference.Id, selected, optionalLabel);
                    });
#if WINDOWS
                await Platforms.Windows.MenuEditorWindow.ShowAsync(Window!, mapping);
#endif
            }
        }
        catch (Exception ex) { await DisplayAlert("Window mapping unavailable", ex.Message, "OK"); }
        finally
        {
            _editorOpen = false;
            _vm.PreviewsEnabled = !_isClosing;
        }
        if (chooseSettings) await ShowSettingsAsync();
    }

    private async void OpenSettings(object? sender, EventArgs args)
    {
        // AI Agent Generated(for Enrico): share Settings opening between its button and runtime recovery prompts.
        await ShowSettingsAsync();
    }

    private async Task ShowSettingsAsync()
    {
        // AI Agent Generated(for Enrico): use the shared modal guard and suspend previews under the settings popup.
        if (_isClosing || _editorOpen) return;
        _editorOpen = true;
        _vm.PreviewsEnabled = false;
        try
        {
            var settings = new SettingsPage(_profileCatalog,
                () => _menuEntries.ToList(), items =>
                {
                    // AI Agent Generated(for Enrico): persist loaded profiles as the startup menu before updating UI.
                    _menuSettings.Save(items);
                    _menuEntries = items.ToList();
                    RenderMenu();
                    ProfileRecoveryBanner.IsVisible = false;
                }, UpdateActiveProfile);
#if WINDOWS
            await Platforms.Windows.MenuEditorWindow.ShowAsync(Window!, settings);
#endif
        }
        catch (Exception ex) { await DisplayAlert("Settings unavailable", ex.Message, "OK"); }
        finally
        {
            _editorOpen = false;
            _vm.PreviewsEnabled = !_isClosing;
        }
    }

    private async Task CheckActiveProfileAsync(bool loadProfile = false)
    {
        // AI Agent Generated(for Enrico): keep the last menu usable while explaining current-file errors and offering recovery.
        if (_isClosing || _editorOpen || _checkingProfile || (!loadProfile && DateTimeOffset.UtcNow - _lastProfileCheck < TimeSpan.FromSeconds(5))) return;
        _lastProfileCheck = DateTimeOffset.UtcNow;
        _checkingProfile = true;
        try
        {
            // AI Agent Generated(for Enrico): invalid profile menus are returned as diagnostics, never thrown out of startup.
            var result = _profileCatalog.LoadCurrent();
            var active = result.Reference;
            var error = result.Error;
            if (error is null)
            {
                // AI Agent Generated(for Enrico): no selected profile means only independent built-in fallback actions at startup.
                if (active is null) { UpdateActiveProfile(null); _profileFailure = null; return; }
                if (loadProfile || !MenuEntry.SameTree(_menuEntries, result.Profile!.Items))
                {
                    // AI Agent Generated(for Enrico): reconcile menu-file edits at runtime so deleted targets cannot retain stale mappings.
                    _menuEntries = result.Profile!.Items.ToList();
                    RenderMenu();
                }
                UpdateActiveProfile(active);
                ProfileRecoveryBanner.IsVisible = false;
            }
            if (error is null) { _profileFailure = null; return; }
            var signature = active?.Id + error;
            if (_profileFailure == signature) return;
            _profileFailure = signature;
            var details = active is null ? error : $"{active.Name}\n{active.FilePath}\n\n{error}";
            ShowProfileRecovery(details);
            // AI Agent Generated(for Enrico): gracefully start with built-in actions when either profile metadata or its menu cannot load.
            if (loadProfile)
            {
                _menuEntries = MenuEntry.Defaults();
                UpdateActiveProfile(null);
                RenderMenu();
            }
            var recovery = loadProfile ? "The application has started with system menu items only; window switching remains available."
                : "The last successfully loaded menu is retained.";
            // AI Agent Generated(for Enrico): DWM previews must be suspended before displaying any recovery modal.
            var previewsWereEnabled = _vm.PreviewsEnabled;
            _vm.PreviewsEnabled = false;
            var chooseProfile = false;
            _editorOpen = true;
            try
            {
                var popup = new ProfileRecoveryPage(details, recovery);
#if WINDOWS
                await Platforms.Windows.MenuEditorWindow.ShowAsync(Window!, popup);
#endif
                chooseProfile = popup.ChooseProfile;
            }
            catch (Exception ex)
            {
                // AI Agent Generated(for Enrico): a failed alert must not remove the persistent alternative-profile action or stop startup.
                System.Diagnostics.Debug.WriteLine($"Profile recovery dialog unavailable: {ex}");
            }
            finally
            {
                // AI Agent Generated(for Enrico): restore normal rendering and keep the persistent recovery action available.
                _editorOpen = false;
                _vm.PreviewsEnabled = !_isClosing && previewsWereEnabled;
            }
            if (chooseProfile) await ShowSettingsAsync();
        }
        finally { _checkingProfile = false; }
    }

    private void UpdateActiveProfile(ProfileReference? profile)
    {
        // AI Agent Generated(for Enrico): keep the overview heading and per-window mapping indicators synchronized.
        _vm.SetActiveProfileName(profile?.Name);
        // AI Agent Generated(for Enrico): each newly activated profile starts with its sub-menus collapsed.
        if (_activeMappingProfile != profile?.Id) _expandedMenus.Clear();
        _activeMappingProfile = profile?.Id;
        foreach (var tile in _vm.Windows) tile.SetMappingProfile(_activeMappingProfile);
        RenderMenu();
    }

    private void ToggleMenu(object? sender, EventArgs args)
    {
        // AI Agent Generated(for Enrico): toggle an inline menu without covering native window previews.
        NavigationMenu.IsVisible = !NavigationMenu.IsVisible;
        var description = NavigationMenu.IsVisible ? "Close menu" : "Open menu";
        SemanticProperties.SetDescription(MenuButton, description);
        ToolTipProperties.SetText(MenuButton, description);
        if (!NavigationMenu.IsVisible) MenuButton.Focus();
    }

    protected override void OnDisappearing()
    {
        // AI Agent Generated(for Enrico): stop refresh when this page is no longer visible.
        _refreshTimer.Stop();
        _vm.StopTracking();
        base.OnDisappearing();
    }

    private void WindowDestroying(object? sender, EventArgs args)
    {
        // AI Agent Generated(for Enrico): unhook foreground tracking before the UI dispatcher is destroyed.
        _isClosing = true;
        _refreshTimer.Stop();
        _vm.PreviewsEnabled = false;
#if WINDOWS
        Platforms.Windows.WindowActionsMenu.CloseAll();
        Platforms.Windows.WindowPreviewHandler.Shutdown();
#endif
        _vm.StopTracking();
        if (_trackedWindow is not null) _trackedWindow.Destroying -= WindowDestroying;
        _trackedWindow = null;
    }
}
