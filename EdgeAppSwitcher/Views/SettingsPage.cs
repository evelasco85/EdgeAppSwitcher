using EdgeAppSwitcher.Models;
using EdgeAppSwitcher.Services;

namespace EdgeAppSwitcher.Views;

// AI Agent Generated(for Enrico): manage portable profile files and a persistent ordered profile list.
public sealed class SettingsPage : ContentPage, IModalForm
{
    private readonly ProfileCatalog _store;
    private ProfileIndex _index;
    private readonly Func<List<MenuEntry>> _current;
    private readonly Action<List<MenuEntry>> _apply;
    // AI Agent Generated(for Enrico): synchronize the overview caption after activation, creation, renaming or removal.
    private readonly Action<ProfileReference?> _profileChanged;
    private readonly VerticalStackLayout _rows = new() { Spacing = 2, MinimumWidthRequest = 760 };
    // AI Agent Generated(for Enrico): display profile identity and file location as separate bordered value fields.
    private readonly Label _active = new() { TextColor = Color.FromArgb("#64D8FF"), FontAttributes = FontAttributes.Bold, FontSize = 18 };
    private readonly Label _location = new() { TextColor = Colors.White, LineBreakMode = LineBreakMode.WordWrap, FontFamily = "Consolas" };
    private readonly Label _status = new() { TextColor = Color.FromArgb("#64D8FF") };
    private bool _busy;
    // AI Agent Generated(for Enrico): monitor a current file becoming unavailable while Settings is open.
    private readonly IDispatcherTimer _fileTimer;
    private string? _notifiedFailure;
    public Action? CloseRequested { get; set; }
#if WINDOWS
    // AI Agent Generated(for Enrico): scope Escape handling to this popup.
    private Microsoft.UI.Xaml.UIElement? _host;
    private Microsoft.UI.Xaml.Input.KeyboardAccelerator? _escape;
#endif

    public SettingsPage(ProfileCatalog store, Func<List<MenuEntry>> current, Action<List<MenuEntry>> apply, Action<ProfileReference?> profileChanged)
    {
        // AI Agent Generated(for Enrico): present current profile information above the ordered file grid.
        _store = store;
        _index = store.Load();
        _current = current;
        _apply = apply;
        _profileChanged = profileChanged;
        Title = "Settings - Profiles";
        BackgroundColor = Color.FromArgb("#101114");
        var commands = new HorizontalStackLayout { Spacing = 12 };
        commands.Add(ActionButton("Add New Profile", AddAsync));
        var close = new Button { Text = "Close", MinimumHeightRequest = 48 };
        close.Clicked += async (_, _) => await CancelAsync();
        commands.Add(close);
        var fileCommands = new HorizontalStackLayout { Spacing = 12 };
        fileCommands.Add(ActionButton("Load", ImportAsync));
        fileCommands.Add(ActionButton("Save/Update", UpdateAsync));
        var information = new VerticalStackLayout { Spacing = 12 };
        information.Add(commands);
        var currentFields = new Grid { RowSpacing = 10, ColumnSpacing = 16,
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto) },
            ColumnDefinitions = { new(new GridLength(180)), new(GridLength.Star) } };
        currentFields.Add(new Label { Text = "Current Profile:", TextColor = Colors.White, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center });
        currentFields.Add(new Border { BackgroundColor = Color.FromArgb("#202329"), Stroke = Color.FromArgb("#3B414A"), Padding = 10, Content = _active }, 1);
        currentFields.Add(new Label { Text = "Current Profile (file) location:", TextColor = Colors.White, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center }, 0, 1);
        currentFields.Add(new Border { BackgroundColor = Color.FromArgb("#202329"), Stroke = Color.FromArgb("#3B414A"), Padding = 10, Content = _location }, 1, 1);
        information.Add(currentFields);
        information.Add(fileCommands);
        information.Add(new Label { Text = "Load imports a profile file. Activate applies its settings. Hover a row to see its file location and any error. Delete removes the list entry and keeps the file.", TextColor = Color.FromArgb("#AEB5BF") });
        var layout = new Grid { Padding = 20, RowSpacing = 14, RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
        layout.Add(information);
        layout.Add(new Border { Stroke = Color.FromArgb("#3B414A"), Padding = 8,
            // AI Agent Generated(for Enrico): keep both scrollbars available within the bounded profile-table viewport.
            Content = new ScrollView { Orientation = ScrollOrientation.Both, VerticalScrollBarVisibility = ScrollBarVisibility.Always,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Always, Content = _rows } }, 0, 1);
        layout.Add(_status, 0, 2);
        Content = layout;
        _fileTimer = Dispatcher.CreateTimer();
        _fileTimer.Interval = TimeSpan.FromSeconds(5);
        _fileTimer.Tick += async (_, _) => await CheckCurrentAsync();
        // AI Agent Generated(for Enrico): native dialogs require the popup's loaded XamlRoot.
        Loaded += (_, _) =>
        {
            _fileTimer.Start();
            Dispatcher.Dispatch(async () => await CheckCurrentAsync());
        };
        Render();
    }

    private Button ActionButton(string title, Func<Task> action)
    {
        // AI Agent Generated(for Enrico): serialize file operations and show recoverable errors within Settings.
        var button = new Button { Text = title, MinimumHeightRequest = 48 };
        button.Clicked += async (_, _) =>
        {
            // AI Agent Generated(for Enrico): prevent closing or overlapping actions while awaiting confirmation or a picker.
            if (_busy) return;
            _busy = true;
            try { await action(); }
            catch (Exception ex) { await DisplayAlert("Profile operation failed", ex.Message, "OK"); }
            finally { _busy = false; Render(); await CheckCurrentAsync(); }
        };
        return button;
    }

    private void Render()
    {
        // AI Agent Generated(for Enrico): recheck files and preserve invalid references with visible diagnostics.
        var active = _index.Profiles.FirstOrDefault(p => p.Id == _index.ActiveId);
        _profileChanged(active);
        _active.Text = active?.Name ?? "None";
        _location.Text = active?.FilePath ?? "Not assigned";
        ToolTipProperties.SetText(_location, active?.FilePath ?? "Create or activate a profile.");
        _rows.Clear();
        var header = Row();
        foreach (var (name, column) in new[] { ("Profile", 0), ("Activate", 1), ("Up", 2), ("Down", 3), ("Delete", 4), ("Rename", 5), ("Edit menu", 6) })
            header.Add(new Label { Text = name, TextColor = Colors.White, FontAttributes = FontAttributes.Bold }, column);
        _rows.Add(header);
        var errors = 0;
        for (var i = 0; i < _index.Profiles.Count; i++)
        {
            var profile = _index.Profiles[i];
            var position = i;
            var error = _store.Error(profile);
            if (error is not null) errors++;
            var row = Row();
            row.BackgroundColor = Color.FromArgb(i % 2 == 0 ? "#202329" : "#181B20");
            var tooltip = profile.FilePath + (error is null ? "" : "\nError: " + error);
            ToolTipProperties.SetText(row, tooltip);
            var label = new Label { Text = (error is null ? "" : "\u26A0 ") + profile.Name + (profile.Id == _index.ActiveId ? " (current)" : ""),
                TextColor = error is null ? Colors.White : Color.FromArgb("#FF7373"), VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap };
            ToolTipProperties.SetText(label, tooltip);
            SemanticProperties.SetDescription(label, tooltip);
            row.Add(label);
            var activate = ActionButton("Activate", () => ActivateAsync(profile));
            // AI Agent Generated(for Enrico): only the current profile has its Activate action disabled; other files validate on click.
            activate.IsEnabled = profile.Id != _index.ActiveId;
            row.Add(activate, 1);
            var up = ActionButton("Up", () => MoveAsync(position, -1));
            up.IsEnabled = i > 0;
            row.Add(up, 2);
            var down = ActionButton("Down", () => MoveAsync(position, 1));
            down.IsEnabled = i < _index.Profiles.Count - 1;
            row.Add(down, 3);
            row.Add(ActionButton("Delete", () => DeleteAsync(profile)), 4);
            row.Add(ActionButton("Rename", () => RenameAsync(profile)), 5);
            // AI Agent Generated(for Enrico): each row edits its own file without requiring activation.
            row.Add(ActionButton("Edit menu", () => EditMenuAsync(profile)), 6);
            _rows.Add(row);
        }
        if (active is not null)
            _location.TextColor = _store.Error(active) is null ? Colors.White : Color.FromArgb("#FF7373");
        else _location.TextColor = Colors.White;
        if (errors > 0) _status.Text = $"Warning: {errors} profile file(s) unavailable or invalid. Hover the red names for details.";
        else if (_status.Text?.StartsWith("Warning:", StringComparison.Ordinal) == true) _status.Text = "All profile files are available.";
    }

    private static Grid Row()
    {
        // AI Agent Generated(for Enrico): align profile names and per-row actions inside the scrollable grid.
        return new Grid { Padding = 6, ColumnSpacing = 8, MinimumHeightRequest = 48,
            ColumnDefinitions = { new(GridLength.Star), new(new GridLength(90)), new(new GridLength(50)), new(new GridLength(65)), new(new GridLength(70)), new(new GridLength(85)), new(new GridLength(100)) } };
    }

    private async Task AddAsync()
    {
        // AI Agent Generated(for Enrico): create an independent profile instead of copying the current menu.
        var name = await DisplayPromptAsync("Add New Profile", "Profile name", "Create", "Cancel");
        if (name is null) return;
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidDataException("Enter a profile name.");
#if WINDOWS
        // AI Agent Generated(for Enrico): canceling Save As must not create a file or change the active profile.
        var location = await Platforms.Windows.ProfileFilePicker.SaveAsync(Window!, name.Trim());
        if (location is null) return;
        _index = _store.Create(_index, name, location);
        // AI Agent Generated(for Enrico): creation activates the new profile's own system-only menu immediately.
        var created = _index.Profiles.Single(p => p.Id == _index.ActiveId);
        _apply(_store.Read(created).Items.ToList());
#endif
        _status.Text = "New profile created with its own system-only menu. Use Edit menu to add its user items.";
    }

    private async Task ImportAsync()
    {
        // AI Agent Generated(for Enrico): browse for an external file without automatically replacing the active menu.
#if WINDOWS
        var location = await Platforms.Windows.ProfileFilePicker.PickAsync(Window!);
        if (location is null) return;
        _index = _store.Import(_index, location, out var added);
        _status.Text = added ? "Profile imported. Choose Activate to apply it." : "This profile file is already in the list.";
#else
        await Task.CompletedTask;
#endif
    }

    private async Task ActivateAsync(ProfileReference reference)
    {
        // AI Agent Generated(for Enrico): validate the file again and confirm replacing current settings.
        if (reference.Id == _index.ActiveId) return;
        var profile = _store.Read(reference);
        if (!await DisplayAlert("Activate profile?", $"Apply \"{profile.Name}\"? Save the current settings first if you want to keep them.", "Activate", "Cancel")) return;
        var next = _index with { ActiveId = reference.Id };
        _store.Save(next);
        try { _apply(profile.Items.ToList()); }
        catch { _store.Save(_index); throw; }
        _index = next;
        _status.Text = $"Activated {profile.Name}.";
    }

    private async Task RenameAsync(ProfileReference reference)
    {
        // AI Agent Generated(for Enrico): update the profile's display name while preserving its file location and menu.
        var name = await DisplayPromptAsync("Rename profile", "Profile name", "Update", "Cancel", initialValue: reference.Name);
        if (name is null) return;
        _index = _store.Rename(_index, reference, name);
        _status.Text = "Profile name updated.";
    }

    private async Task EditMenuAsync(ProfileReference reference)
    {
        // AI Agent Generated(for Enrico): load a detached draft from the clicked profile and keep Settings blocked until it closes.
        var profile = _store.Read(reference);
        var editor = new MenuEditorPage(profile.Items.ToList(), items =>
        {
            // AI Agent Generated(for Enrico): persist only this profile; refresh the live menu only for the active profile.
            _store.Update(reference, items);
            if (_index.ActiveId == reference.Id) _apply(items.ToList());
            return Task.CompletedTask;
        }, menuPath: reference.Name) { Title = $"Edit menu - {reference.Name}" };
#if WINDOWS
        await Platforms.Windows.MenuEditorWindow.ShowAsync(Window!, editor);
#else
        await Task.CompletedTask;
#endif
        _status.Text = $"Menu editor closed for {reference.Name}.";
    }

    private async Task UpdateAsync()
    {
        // AI Agent Generated(for Enrico): overwrite only the active profile and require explicit confirmation.
        var active = _index.Profiles.FirstOrDefault(p => p.Id == _index.ActiveId)
            ?? throw new InvalidOperationException("Add or activate a profile before saving.");
        if (!await DisplayAlert("Save/Update profile?", $"Save the current menu to \"{active.FilePath}\"?", "Save", "Cancel")) return;
        _store.Update(active, _current());
        _status.Text = "Current profile updated.";
    }

    private Task MoveAsync(int position, int delta)
    {
        // AI Agent Generated(for Enrico): persist ordering independently of file contents or active selection.
        var profiles = _index.Profiles.ToList();
        var item = profiles[position];
        profiles.RemoveAt(position);
        profiles.Insert(position + delta, item);
        var next = _index with { Profiles = profiles };
        _store.Save(next);
        _index = next;
        return Task.CompletedTask;
    }

    private async Task DeleteAsync(ProfileReference reference)
    {
        // AI Agent Generated(for Enrico): remove a reference without deleting external files or current menu settings.
        if (!await DisplayAlert("Delete profile from list?", $"Remove \"{reference.Name}\"? The profile file and current menu will be kept.", "Remove", "Cancel")) return;
        var next = new ProfileIndex(_index.Profiles.Where(p => p.Id != reference.Id).ToList(), _index.ActiveId == reference.Id ? null : _index.ActiveId);
        _store.Save(next);
        _index = next;
        _status.Text = "Profile removed from list; file kept.";
    }

    public Task CancelAsync()
    {
        // AI Agent Generated(for Enrico): settings actions commit explicitly; closing cannot interrupt an operation.
        if (!_busy) CloseRequested?.Invoke();
        return Task.CompletedTask;
    }

    private async Task CheckCurrentAsync()
    {
        // AI Agent Generated(for Enrico): prompt once per current-file error and offer a replacement file browser.
        if (_busy) return;
        var active = _index.Profiles.FirstOrDefault(p => p.Id == _index.ActiveId);
        var error = active is null ? null : _store.Error(active);
        if (error is null) { _notifiedFailure = null; return; }
        var signature = active!.Id + error;
        if (_notifiedFailure == signature) return;
        _notifiedFailure = signature;
        _busy = true;
        try
        {
            Render();
            if (await DisplayAlert("Current profile cannot be loaded", $"{active.Name}\n{active.FilePath}\n\n{error}\n\nChoose another profile with Activate, or browse for a replacement. The last loaded menu is retained until you choose another profile.", "Browse for profile", "Choose from list"))
                await ImportAsync();
        }
        catch (Exception ex)
        {
            // AI Agent Generated(for Enrico): keep the grid and Load action usable when an automatic alert fails.
            _status.Text = "Current profile cannot load: " + error + " Select another profile or use Load. " + ex.Message;
        }
        finally { _busy = false; Render(); }
    }

    protected override void OnAppearing()
    {
        // AI Agent Generated(for Enrico): avoid requesting native alerts before the popup has loaded.
        base.OnAppearing();
        if (IsLoaded) { _fileTimer.Start(); Dispatcher.Dispatch(async () => await CheckCurrentAsync()); }
    }

    protected override void OnHandlerChanged()
    {
        // AI Agent Generated(for Enrico): close Settings with Escape using a scoped native accelerator.
        base.OnHandlerChanged();
#if WINDOWS
        if (_escape is not null) _host?.KeyboardAccelerators.Remove(_escape);
        _host = Handler?.PlatformView as Microsoft.UI.Xaml.UIElement;
        if (_host is null) return;
        _escape = new() { Key = global::Windows.System.VirtualKey.Escape };
        _escape.Invoked += async (_, args) =>
        {
            // AI Agent Generated(for Enrico): prevent Escape from closing the popup during a confirmation.
            args.Handled = true;
            await CancelAsync();
        };
        _host.KeyboardAccelerators.Add(_escape);
#endif
    }

    protected override void OnDisappearing()
    {
        // AI Agent Generated(for Enrico): remove native hooks when disposing the settings window.
        _fileTimer.Stop();
#if WINDOWS
        if (_escape is not null) _host?.KeyboardAccelerators.Remove(_escape);
        _host = null;
        _escape = null;
#endif
        base.OnDisappearing();
    }
}
