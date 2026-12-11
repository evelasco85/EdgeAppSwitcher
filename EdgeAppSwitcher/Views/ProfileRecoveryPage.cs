namespace EdgeAppSwitcher.Views;

// AI Agent Generated(for Enrico): show readable startup diagnostics in a movable, scrollable owned popup.
public sealed class ProfileRecoveryPage : ContentPage, IModalForm
{
    public Action? CloseRequested { get; set; }
    public bool ChooseProfile { get; private set; }
#if WINDOWS
    // AI Agent Generated(for Enrico): keep Escape handling scoped to the recovery form.
    private Microsoft.UI.Xaml.UIElement? _host;
    private Microsoft.UI.Xaml.Input.KeyboardAccelerator? _escape;
#endif

    public ProfileRecoveryPage(string details, string recovery)
    {
        // AI Agent Generated(for Enrico): give error text a selectable, scrolling viewport instead of a fixed native message box.
        Title = "Profile or menu could not be loaded";
        BackgroundColor = Color.FromArgb("#101114");
        var layout = new Grid { Padding = 24, RowSpacing = 16,
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto) } };
        layout.Add(new Label { Text = "Profile or menu could not be loaded", TextColor = Colors.White, FontSize = 22, FontAttributes = FontAttributes.Bold });
        layout.Add(new Editor { Text = details, IsReadOnly = true, TextColor = Colors.Black, BackgroundColor = Colors.White,
            FontSize = 15, AutoSize = EditorAutoSizeOption.Disabled }, 0, 1);
        layout.Add(new Label { Text = recovery + " Choose another profile in Settings, or continue using the overview.", TextColor = Colors.White }, 0, 2);
        var buttons = new HorizontalStackLayout { Spacing = 12 };
        var settings = new Button { Text = "Open Settings", MinimumHeightRequest = 48 };
        settings.Clicked += (_, _) =>
        {
            // AI Agent Generated(for Enrico): close recovery before opening Settings to avoid overlapping native modal windows.
            ChooseProfile = true;
            CloseRequested?.Invoke();
        };
        var proceed = new Button { Text = "Continue", MinimumHeightRequest = 48 };
        proceed.Clicked += async (_, _) => await CancelAsync();
        buttons.Add(settings);
        buttons.Add(proceed);
        layout.Add(buttons, 0, 3);
        Content = layout;
    }

    public Task CancelAsync()
    {
        // AI Agent Generated(for Enrico): Escape, Continue and the title-bar X all keep the application running.
        CloseRequested?.Invoke();
        return Task.CompletedTask;
    }

    protected override void OnHandlerChanged()
    {
        // AI Agent Generated(for Enrico): allow keyboard dismissal of the recovery popup.
        base.OnHandlerChanged();
#if WINDOWS
        if (_escape is not null) _host?.KeyboardAccelerators.Remove(_escape);
        _host = Handler?.PlatformView as Microsoft.UI.Xaml.UIElement;
        if (_host is null) return;
        _escape = new() { Key = global::Windows.System.VirtualKey.Escape };
        _escape.Invoked += async (_, args) =>
        {
            // AI Agent Generated(for Enrico): consume Escape without closing the overview.
            args.Handled = true;
            await CancelAsync();
        };
        _host.KeyboardAccelerators.Add(_escape);
#endif
    }

    protected override void OnDisappearing()
    {
        // AI Agent Generated(for Enrico): release the native accelerator during popup teardown.
#if WINDOWS
        if (_escape is not null) _host?.KeyboardAccelerators.Remove(_escape);
        _host = null;
        _escape = null;
#endif
        base.OnDisappearing();
    }
}
