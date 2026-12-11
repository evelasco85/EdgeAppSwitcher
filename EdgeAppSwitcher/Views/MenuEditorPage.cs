using EdgeAppSwitcher.Models;
using EdgeAppSwitcher.Services;
// AI Agent Generated(for Enrico): use MAUI flex layout enums for wrapping item actions.
using Microsoft.Maui.Layouts;

namespace EdgeAppSwitcher.Views;

// AI Agent Generated(for Enrico): edit a detached menu draft in a modal form.
public sealed class MenuEditorPage : ContentPage, IModalForm
{
    private readonly List<MenuEntry> _items;
    private List<MenuEntry> _saved;
    private readonly Func<List<MenuEntry>, Task> _save;
    // AI Agent Generated(for Enrico): use the same form for top-level menus and their single child level.
    private readonly string? _parentId;
    private readonly string _menuPath;
    // AI Agent Generated(for Enrico): lay out actions inline on wider tables without rebuilding edited textbox controls.
    private readonly List<(Grid Row, FlexLayout? Actions)> _rowLayouts = [];
    private Label _actionsHeading = new() { Text = "Actions", TextColor = Colors.White, FontAttributes = FontAttributes.Bold };
    private double _tableWidth;
    // AI Agent Generated(for Enrico): display aligned menu rows within a bounded scrollable table.
    private readonly VerticalStackLayout _rows = new() { Spacing = 1 };
    // AI Agent Generated(for Enrico): use readable dark text on a light input in every focus state.
    private readonly Entry _title = new() { Placeholder = "Menu item name", TextColor = Colors.Black, BackgroundColor = Colors.White, PlaceholderColor = Color.FromArgb("#555555") };
    private readonly Label _message = new() { TextColor = Color.FromArgb("#64D8FF") };
    private bool _busy;
    // AI Agent Generated(for Enrico): let the owned window close only after the editor accepts the operation.
    public Action? CloseRequested { get; set; }
#if WINDOWS
    // AI Agent Generated(for Enrico): scope Escape handling to this editor's native view.
    private Microsoft.UI.Xaml.UIElement? _escapeHost;
    private Microsoft.UI.Xaml.Input.KeyboardAccelerator? _escapeKey;
#endif

    public MenuEditorPage(List<MenuEntry> items, Func<List<MenuEntry>, Task> save, string? parentId = null, string menuPath = "Menu")
    {
        // AI Agent Generated(for Enrico): keep the editor and every child draft independent until Save succeeds.
        _items = MenuEntry.CopyTree(items);
        _saved = MenuEntry.CopyTree(items);
        _save = save;
        _parentId = parentId;
        _menuPath = menuPath;
        Title = parentId is null ? "Edit menu" : $"Edit sub-menu - {menuPath}";
        BackgroundColor = Color.FromArgb("#101114");
        var buttons = new VerticalStackLayout { Spacing = 8 };
        buttons.Add(ActionButton("Save", async () => await SaveAsync(false)));
        buttons.Add(ActionButton("Save and Exit", async () => await SaveAsync(true)));
        buttons.Add(ActionButton("Cancel", CancelAsync));
        var add = new VerticalStackLayout { Spacing = 8 };
        add.Add(new Label { Text = "Add a user-defined item (no action assigned)", TextColor = Colors.White, FontSize = 18 });
        add.Add(_title);
        add.Add(ActionButton("Add item", AddAsync));
        // AI Agent Generated(for Enrico): keep add/save/cancel controls on the left of the scrolling item table.
        var controls = new VerticalStackLayout { Spacing = 16 };
        controls.Add(add);
        controls.Add(_message);
        controls.Add(buttons);
        var body = new Grid
        {
            ColumnSpacing = 16,
            ColumnDefinitions = { new(new GridLength(230)), new(GridLength.Star) }
        };
        body.Add(new ScrollView { Content = controls });
        var table = new Border
        {
            Stroke = Color.FromArgb("#3B414A"), StrokeThickness = 1, Padding = 8,
            // AI Agent Generated(for Enrico): fit row actions in the viewport instead of hiding them in horizontal overflow.
            Content = new ScrollView { Orientation = ScrollOrientation.Vertical, VerticalScrollBarVisibility = ScrollBarVisibility.Always, Content = _rows }
        };
        table.SizeChanged += (_, _) =>
        {
            // AI Agent Generated(for Enrico): keep every action accessible on smaller screens with the existing wrapping fallback.
            _tableWidth = table.Width - 16;
            UpdateRowLayouts();
        };
        body.Add(table, 1);
        var layout = new Grid
        {
            Padding = 20, RowSpacing = 16,
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Star) }
        };
        // AI Agent Generated(for Enrico): identify the edited hierarchy and explain child-save scope.
        var heading = new VerticalStackLayout { Spacing = 4 };
        heading.Add(new Label { Text = parentId is null ? "Edit menu" : $"Edit sub-menu: {menuPath}", TextColor = Colors.White, FontSize = 20 });
        heading.Add(new Label { Text = parentId is null ? "Move items up/down; system items cannot be deleted."
            : $"Parent ID: {parentId}. Save applies to the parent draft; save the top-level menu to write the profile file.", TextColor = Color.FromArgb("#AEB5BF"), LineBreakMode = LineBreakMode.WordWrap });
        layout.Add(heading);
        layout.Add(body, 0, 1);
        // AI Agent Generated(for Enrico): keep the form compact and centered on wide displays.
        layout.HorizontalOptions = LayoutOptions.Fill;
        Content = layout;
        RenderRows();
    }

    private static Button ActionButton(string text, Func<Task> action)
    {
        // AI Agent Generated(for Enrico): provide consistent touch and keyboard targets.
        var button = new Button { Text = text, MinimumHeightRequest = 48 };
        button.Clicked += async (_, _) => await action();
        return button;
    }

    private void RenderRows()
    {
        // AI Agent Generated(for Enrico): expose ordering for all items and deletion only for user items.
        _rows.Clear();
        _rowLayouts.Clear();
        // AI Agent Generated(for Enrico): use the same column sizes for table headings and item cells.
        var header = CreateTableRow();
        foreach (var (text, column) in new[] { ("#", 0), ("Name", 1), ("Type", 2), ("Show", 3) })
            header.Add(new Label { Text = text, TextColor = Colors.White, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center }, column);
        header.BackgroundColor = Color.FromArgb("#303640");
        // AI Agent Generated(for Enrico): create a new heading per rebuilt header rather than reparenting a live native view.
        _actionsHeading = new Label { Text = "Actions", TextColor = Colors.White, FontAttributes = FontAttributes.Bold };
        header.Add(_actionsHeading, 4);
        _rowLayouts.Add((header, null));
        _rows.Add(header);
        for (var index = 0; index < _items.Count; index++)
        {
            var item = _items[index];
            var position = index;
            var row = CreateTableRow();
            // AI Agent Generated(for Enrico): keep actions beneath their item and wrap them within the default popup width.
            var actions = new FlexLayout { Direction = FlexDirection.Row, Wrap = FlexWrap.Wrap };
            row.BackgroundColor = Color.FromArgb(index % 2 == 0 ? "#202329" : "#181B20");
            row.Add(new Label { Text = (index + 1).ToString(), TextColor = Colors.White, VerticalOptions = LayoutOptions.Center });
            row.Add(new Label { Text = item.IsSystem ? "System" : "User", TextColor = Color.FromArgb("#AEB5BF"), VerticalOptions = LayoutOptions.Center }, 2);
            // AI Agent Generated(for Enrico): allow direct renaming while preserving the user item's GUID.
            if (item.IsSystem)
                row.Add(new Label { Text = item.Title, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.WordWrap }, 1);
            else
            {
                var name = new Entry { Text = item.Title, TextColor = Colors.Black, BackgroundColor = Colors.White, Placeholder = "Item name", PlaceholderColor = Colors.Gray };
                SemanticProperties.SetDescription(name, "Rename user-defined menu item");
                ToolTipProperties.SetText(name, $"ID: {item.Id}");
                name.TextChanged += (_, args) =>
                {
                    // AI Agent Generated(for Enrico): modify the draft label without changing its stable identity.
                    var current = _items.FindIndex(i => i.Id == item.Id);
                    if (current < 0) return;
                    _items[current] = _items[current] with { Title = args.NewTextValue ?? string.Empty };
                    _message.Text = "Unsaved changes";
                };
                row.Add(name, 1);
            }
            var up = ActionButton("Up", () => MoveAsync(position, -1));
            up.IsEnabled = index > 0;
            SemanticProperties.SetDescription(up, $"Move {item.Title} up");
            up.Margin = new Thickness(0, 0, 6, 6);
            actions.Add(up);
            var down = ActionButton("Down", () => MoveAsync(position, 1));
            down.IsEnabled = index < _items.Count - 1;
            SemanticProperties.SetDescription(down, $"Move {item.Title} down");
            down.Margin = new Thickness(0, 0, 6, 6);
            actions.Add(down);
            var delete = ActionButton("Delete", () => DeleteAsync(item.Id));
            delete.IsEnabled = !item.IsSystem;
            SemanticProperties.SetDescription(delete, $"Delete {item.Title}");
            delete.Margin = new Thickness(0, 0, 6, 6);
            actions.Add(delete);
            // AI Agent Generated(for Enrico): preserve hidden items in the draft and apply visibility only when saved.
            var visible = new CheckBox { IsChecked = item.IsVisible, Color = Color.FromArgb("#64D8FF"), MinimumHeightRequest = 48 };
            SemanticProperties.SetDescription(visible, $"Show {item.Title} in menu");
            visible.CheckedChanged += (_, args) =>
            {
                // AI Agent Generated(for Enrico): use stable identity even after rows are rebuilt or reordered.
                var current = _items.FindIndex(i => i.Id == item.Id);
                if (current < 0) return;
                _items[current] = _items[current] with { IsVisible = args.Value };
                _message.Text = "Unsaved changes";
            };
            row.Add(visible, 3);
            // AI Agent Generated(for Enrico): only user-defined top-level items can own sub-menus.
            if (_parentId is null && !item.IsSystem)
            {
                var children = ActionButton("Edit Sub-menu", () => EditChildrenAsync(item.Id));
                SemanticProperties.SetDescription(children, $"Edit sub-menu of {item.Title}");
                ToolTipProperties.SetText(children, $"ID: {item.Id}\nChild items: {item.Children?.Count ?? 0}");
                children.Margin = new Thickness(0, 0, 6, 6);
                actions.Add(children);
            }
            row.Add(actions, 0, 1);
            Grid.SetColumnSpan(actions, 4);
            _rowLayouts.Add((row, actions));
            _rows.Add(row);
        }
        UpdateRowLayouts();
    }

    private Grid CreateTableRow()
    {
        // AI Agent Generated(for Enrico): align item details with a separate wrapping actions row.
        var row = new Grid
        {
            Padding = 6, ColumnSpacing = 6, MinimumHeightRequest = 48,
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto) }, RowSpacing = 6,
            ColumnDefinitions = { new(new GridLength(28)), new(GridLength.Star), new(new GridLength(58)),
                new(new GridLength(48)), new(new GridLength(0)) }
        };
        return row;
    }

    private void UpdateRowLayouts()
    {
        // AI Agent Generated(for Enrico): use one-line rows where labels, checkboxes and actions all fit comfortably.
        var inline = _tableWidth >= (_parentId is null ? 740 : 600);
        _actionsHeading.IsVisible = inline;
        foreach (var (row, actions) in _rowLayouts)
        {
            row.ColumnDefinitions[4].Width = new GridLength(inline ? (_parentId is null ? 370 : 230) : 0);
            if (actions is null) continue;
            Grid.SetRow(actions, inline ? 0 : 1);
            Grid.SetColumn(actions, inline ? 4 : 0);
            Grid.SetColumnSpan(actions, inline ? 1 : 4);
            actions.Wrap = inline ? FlexWrap.NoWrap : FlexWrap.Wrap;
            actions.AlignItems = FlexAlignItems.Center;
        }
    }

    private async Task EditChildrenAsync(string id)
    {
        // AI Agent Generated(for Enrico): edit an isolated child draft using the same popup and save/cancel controls.
        if (_busy || _parentId is not null) return;
        var parent = _items.FirstOrDefault(i => i.Id == id);
        if (parent is null || parent.IsSystem) return;
        _busy = true;
        try
        {
            var editor = new MenuEditorPage(parent.Children ?? [], children =>
            {
                // AI Agent Generated(for Enrico): child Save updates only the parent draft until the root menu is saved.
                var position = _items.FindIndex(i => i.Id == id);
                if (position < 0) throw new InvalidOperationException("The parent menu item no longer exists.");
                _items[position] = _items[position] with { Children = MenuEntry.CopyTree(children) };
                _message.Text = MenuEntry.SameTree(_items, _saved) ? "No changes" : "Unsaved changes";
                return Task.CompletedTask;
            }, parent.Id, $"{_menuPath} > {parent.Title}");
#if WINDOWS
            await Platforms.Windows.MenuEditorWindow.ShowAsync(Window!, editor);
#else
            await Task.CompletedTask;
#endif
        }
        catch (Exception ex) { await DisplayAlert("Could not edit sub-menu", ex.Message, "OK"); }
        finally { _busy = false; RenderRows(); }
    }

    private async Task DeleteAsync(string id)
    {
        // AI Agent Generated(for Enrico): require explicit confirmation before removing a user item from the draft.
        if (_busy) return;
        var item = _items.FirstOrDefault(i => i.Id == id);
        if (item is null || item.IsSystem) return;
        _busy = true;
        try
        {
            if (!await DisplayAlert("Delete menu item?", $"Delete \"{item.Title}\" and its sub-menu hierarchy? This change will be applied when you save the menu.", "Delete", "Keep item")) return;
            _items.RemoveAll(i => i.Id == id);
            _message.Text = "Unsaved changes";
            RenderRows();
        }
        finally { _busy = false; }
    }

    private Task MoveAsync(int position, int direction)
    {
        // AI Agent Generated(for Enrico): preserve item identity while changing its menu position.
        var item = _items[position];
        _items.RemoveAt(position);
        _items.Insert(position + direction, item);
        _message.Text = "Unsaved changes";
        RenderRows();
        return Task.CompletedTask;
    }

    private async Task AddAsync()
    {
        // AI Agent Generated(for Enrico): reject empty labels without losing the draft.
        if (string.IsNullOrWhiteSpace(_title.Text))
        {
            await DisplayAlert("Incomplete item", "Enter a menu item name.", "OK");
            return;
        }
        _items.Add(new MenuEntry(Guid.NewGuid().ToString(), _title.Text.Trim(), ParentId: _parentId));
        _title.Text = string.Empty;
        _message.Text = "Unsaved changes";
        RenderRows();
    }

    private async Task SaveAsync(bool exit)
    {
        // AI Agent Generated(for Enrico): persist before accepting a new baseline or closing the form.
        if (_busy) return;
        _busy = true;
        try
        {
            if (!string.IsNullOrWhiteSpace(_title.Text))
            {
                await DisplayAlert("Unadded item", "Press Add item to include the item, or clear its name before saving.", "OK");
                return;
            }
            MenuSettings.Validate(_items, _parentId);
            await _save(MenuEntry.CopyTree(_items));
            _saved = MenuEntry.CopyTree(_items);
            _message.Text = "Saved";
            if (exit) CloseRequested?.Invoke();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Could not save menu", ex.Message, "OK");
        }
        finally { _busy = false; }
    }

    public async Task CancelAsync()
    {
        // AI Agent Generated(for Enrico): confirm discarding outstanding list or input changes.
        if (_busy) return;
        _busy = true;
        try
        {
            var dirty = !MenuEntry.SameTree(_items, _saved) || !string.IsNullOrWhiteSpace(_title.Text);
            if (dirty && !await DisplayAlert("Unsaved changes", "Discard outstanding changes and close the form?", "Discard", "Keep editing")) return;
            CloseRequested?.Invoke();
        }
        finally { _busy = false; }
    }

    protected override bool OnBackButtonPressed()
    {
        // AI Agent Generated(for Enrico): route back navigation through the same discard confirmation.
        _ = CancelAsync();
        return true;
    }

    protected override void OnAppearing()
    {
        // AI Agent Generated(for Enrico): Escape must invoke the same Cancel path as the button.
        base.OnAppearing();
#if WINDOWS
        AttachEscape();
#endif
    }

    protected override void OnHandlerChanged()
    {
        // AI Agent Generated(for Enrico): attach after native view creation if appearance happened earlier.
        base.OnHandlerChanged();
#if WINDOWS
        AttachEscape();
#endif
    }

    protected override void OnDisappearing()
    {
        // AI Agent Generated(for Enrico): release keyboard hooks when the editor closes.
#if WINDOWS
        DetachEscape();
#endif
        base.OnDisappearing();
    }

#if WINDOWS
    private void AttachEscape()
    {
        // AI Agent Generated(for Enrico): use a WinUI accelerator so Escape works from focused entries and buttons.
        DetachEscape();
        if (Handler?.PlatformView is not Microsoft.UI.Xaml.UIElement host) return;
        _escapeHost = host;
        _escapeKey = new Microsoft.UI.Xaml.Input.KeyboardAccelerator { Key = global::Windows.System.VirtualKey.Escape };
        _escapeKey.Invoked += EscapeInvoked;
        host.KeyboardAccelerators.Add(_escapeKey);
    }

    private async void EscapeInvoked(Microsoft.UI.Xaml.Input.KeyboardAccelerator sender,
        Microsoft.UI.Xaml.Input.KeyboardAcceleratorInvokedEventArgs args)
    {
        // AI Agent Generated(for Enrico): consume Escape and preserve the existing unsaved-change warning.
        args.Handled = true;
        await CancelAsync();
    }

    private void DetachEscape()
    {
        // AI Agent Generated(for Enrico): avoid accumulating accelerators across modal visits.
        if (_escapeKey is not null)
        {
            _escapeKey.Invoked -= EscapeInvoked;
            _escapeHost?.KeyboardAccelerators.Remove(_escapeKey);
        }
        _escapeKey = null;
        _escapeHost = null;
    }
#endif
}
