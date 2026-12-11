using EdgeAppSwitcher.Models;

namespace EdgeAppSwitcher.Views;

// AI Agent Generated(for Enrico): map one live window to independent main-menu and child targets using an isolated draft.
public sealed class WindowMappingPage : ContentPage, IModalForm
{
    private readonly WindowMappingDraft _draft;
    // AI Agent Generated(for Enrico): synchronize parent checkboxes and keep expansion separate from mapping selections.
    private readonly Dictionary<string, CheckBox> _checks = [];
    private readonly List<(VerticalStackLayout Children, Button Toggle, string Title)> _groups = [];
    private readonly Button _expandAll = new() { Text = "Collapse All", MinimumHeightRequest = 48 };
    private bool _syncing;
    // AI Agent Generated(for Enrico): edit an optional tile label within the same isolated save/cancel draft.
    private readonly Action<HashSet<string>, string> _save;
    private readonly string _originalLabel;
    private readonly Entry _label = new() { Placeholder = "Optional Label", TextColor = Colors.Black, BackgroundColor = Colors.White, PlaceholderColor = Colors.Gray };
    private bool _busy;
    public Action? CloseRequested { get; set; }
#if WINDOWS
    // AI Agent Generated(for Enrico): route Escape through the same dirty-draft check as Cancel.
    private Microsoft.UI.Xaml.UIElement? _host;
    private Microsoft.UI.Xaml.Input.KeyboardAccelerator? _escape;
#endif

    public WindowMappingPage(string windowTitle, string profileName, List<MenuEntry> items, HashSet<string> existing,
        string existingLabel, Action<HashSet<string>, string> save)
    {
        // AI Agent Generated(for Enrico): show each main item followed immediately by its own indented sub-menu items.
        _save = save;
        _originalLabel = existingLabel;
        _label.Text = existingLabel;
        _draft = new WindowMappingDraft(items, existing);
        Title = "Map to Menu and/or Sub-menu";
        BackgroundColor = Color.FromArgb("#101114");
        var rows = new VerticalStackLayout { Spacing = 6 };
        foreach (var item in items)
        {
            var parentRow = TargetRow(item, false);
            rows.Add(parentRow);
            if (item.Children?.Count > 0)
            {
                // AI Agent Generated(for Enrico): expand/collapse a parent's children without changing checkbox state.
                var children = new VerticalStackLayout { Spacing = 6 };
                foreach (var child in item.Children) children.Add(TargetRow(child, true));
                rows.Add(children);
                // AI Agent Generated(for Enrico): make the disclosure icon visible with a large glyph and contrasting touch target.
                var toggle = new Button { Text = "\u25BC", FontSize = 28, FontAttributes = FontAttributes.Bold,
                    MinimumWidthRequest = 48, HeightRequest = 48, Padding = 0, TextColor = Colors.White,
                    BackgroundColor = Color.FromArgb("#3B414A"), BorderColor = Color.FromArgb("#697281"), BorderWidth = 1, CornerRadius = 8 };
                _groups.Add((children, toggle, item.Title));
                toggle.Clicked += (_, _) => { children.IsVisible = !children.IsVisible; UpdateExpansionControls(); };
                parentRow.Add(toggle, 2);
            }
        }
        if (items.Count == 0) rows.Add(new Label { Text = "This profile has no menu items.", TextColor = Colors.White });
        var heading = new VerticalStackLayout { Spacing = 8 };
        heading.Add(new Label { Text = windowTitle, TextColor = Colors.White, FontSize = 20, FontAttributes = FontAttributes.Bold, LineBreakMode = LineBreakMode.WordWrap });
        // AI Agent Generated(for Enrico): separate profile identity from explanatory copy using a bordered, high-contrast value.
        var profile = new Grid { ColumnSpacing = 12, ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star) } };
        profile.Add(new Label { Text = "Profile:", TextColor = Colors.White, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center });
        profile.Add(new Border { Padding = 10, BackgroundColor = Color.FromArgb("#202329"), Stroke = Color.FromArgb("#64D8FF"), StrokeThickness = 1,
            Content = new Label { Text = profileName, TextColor = Color.FromArgb("#64D8FF"), FontSize = 18, FontAttributes = FontAttributes.Bold } }, 1);
        heading.Add(profile);
        heading.Add(new Label { Text = "Optional Label", TextColor = Colors.White, FontAttributes = FontAttributes.Bold });
        SemanticProperties.SetDescription(_label, "Optional label displayed at the top of this window tile");
        heading.Add(_label);
        heading.Add(new Label { Text = "Selecting a sub-menu also selects its parent. Selecting a parent does not select its sub-menus. Associations and label stay in memory only.", TextColor = Color.FromArgb("#AEB5BF") });
        _expandAll.IsVisible = _groups.Count > 0;
        _expandAll.Clicked += (_, _) =>
        {
            // AI Agent Generated(for Enrico): toggle all groups together without marking the mapping draft dirty.
            var expand = _groups.Any(g => !g.Children.IsVisible);
            foreach (var group in _groups) group.Children.IsVisible = expand;
            UpdateExpansionControls();
        };
        heading.Add(_expandAll);
        UpdateExpansionControls();
        var buttons = new HorizontalStackLayout { Spacing = 12 };
        var saveButton = new Button { Text = "Save", MinimumHeightRequest = 48 };
        saveButton.Clicked += async (_, _) => await SaveAsync();
        var cancel = new Button { Text = "Cancel", MinimumHeightRequest = 48 };
        cancel.Clicked += async (_, _) => await CancelAsync();
        buttons.Add(saveButton);
        buttons.Add(cancel);
        var layout = new Grid { Padding = 24, RowSpacing = 16,
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
        layout.Add(heading);
        layout.Add(new ScrollView { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Always }, 0, 1);
        layout.Add(buttons, 0, 2);
        Content = layout;
    }

    private Grid TargetRow(MenuEntry item, bool child)
    {
        // AI Agent Generated(for Enrico): preserve parent-child display order and stable IDs regardless of repeated names.
        var row = new Grid { Padding = new Thickness(child ? 28 : 8, 6, 8, 6), ColumnSpacing = 12,
            BackgroundColor = Color.FromArgb(child ? "#181B20" : "#202329"), ColumnDefinitions = { new(new GridLength(48)), new(GridLength.Star), new(new GridLength(48)) } };
        var check = new CheckBox { IsChecked = _draft.IsSelected(item.Id), Color = Color.FromArgb("#64D8FF"), MinimumHeightRequest = 48 };
        _checks[item.Id] = check;
        SemanticProperties.SetDescription(check, $"Associate with {(child ? "sub-menu" : "main menu")} {item.Title}");
        check.CheckedChanged += (_, args) =>
        {
            // AI Agent Generated(for Enrico): reflect child-implies-parent rules without recursive checkbox events.
            if (_syncing) return;
            _draft.Select(item.Id, args.Value);
            _syncing = true;
            try { foreach (var pair in _checks) pair.Value.IsChecked = _draft.IsSelected(pair.Key); }
            finally { _syncing = false; }
        };
        row.Add(check);
        row.Add(new Label { Text = item.Title + (item.IsVisible ? "" : " (hidden)"), TextColor = Colors.White,
            FontAttributes = child ? FontAttributes.None : FontAttributes.Bold, VerticalOptions = LayoutOptions.Center }, 1);
        ToolTipProperties.SetText(row, $"ID: {item.Id}\nParent: {item.ParentId ?? "Profile root"}");
        return row;
    }

    private void UpdateExpansionControls()
    {
        // AI Agent Generated(for Enrico): announce each group's action and the global expansion state accessibly.
        foreach (var group in _groups)
        {
            group.Toggle.Text = group.Children.IsVisible ? "\u25BC" : "\u25B6";
            var description = $"{(group.Children.IsVisible ? "Collapse" : "Expand")} {group.Title}";
            SemanticProperties.SetDescription(group.Toggle, description);
            ToolTipProperties.SetText(group.Toggle, description);
        }
        _expandAll.Text = _groups.Any(g => !g.Children.IsVisible) ? "Expand All" : "Collapse All";
    }

    private async Task SaveAsync()
    {
        // AI Agent Generated(for Enrico): commit once, close on success, and retain the draft if the target disappeared.
        if (_busy) return;
        _busy = true;
        try { _save(_draft.Snapshot(), _label.Text ?? string.Empty); CloseRequested?.Invoke(); }
        catch (Exception ex) { await DisplayAlert("Could not save mapping", ex.Message, "OK"); }
        finally { _busy = false; }
    }

    public async Task CancelAsync()
    {
        // AI Agent Generated(for Enrico): reuse menu-form behavior for outstanding changes and title-bar closing.
        if (_busy) return;
        _busy = true;
        try
        {
            if ((_draft.HasChanges || (_label.Text ?? string.Empty) != _originalLabel) &&
                !await DisplayAlert("Unsaved changes", "Discard outstanding mapping or label changes and close the form?", "Discard", "Keep editing")) return;
            CloseRequested?.Invoke();
        }
        finally { _busy = false; }
    }

    protected override void OnHandlerChanged()
    {
        // AI Agent Generated(for Enrico): bind Escape to the same Cancel operation.
        base.OnHandlerChanged();
#if WINDOWS
        if (_escape is not null) _host?.KeyboardAccelerators.Remove(_escape);
        _host = Handler?.PlatformView as Microsoft.UI.Xaml.UIElement;
        if (_host is null) return;
        _escape = new() { Key = global::Windows.System.VirtualKey.Escape };
        _escape.Invoked += async (_, args) =>
        {
            // AI Agent Generated(for Enrico): consume Escape without bypassing the unsaved-changes prompt.
            args.Handled = true;
            await CancelAsync();
        };
        _host.KeyboardAccelerators.Add(_escape);
#endif
    }

    protected override void OnDisappearing()
    {
        // AI Agent Generated(for Enrico): release keyboard hooks when the mapping window closes.
#if WINDOWS
        if (_escape is not null) _host?.KeyboardAccelerators.Remove(_escape);
        _host = null;
        _escape = null;
#endif
        base.OnDisappearing();
    }
}
