namespace EdgeAppSwitcher.Views;

// AI Agent Generated(for Enrico): a platform-neutral surface for a native live window thumbnail.
public sealed class WindowPreview : View
{
    // AI Agent Generated(for Enrico): separate per-tile filtering from global modal preview suspension.
    public static readonly BindableProperty IsTileVisibleProperty = BindableProperty.Create(
        nameof(IsTileVisible), typeof(bool), typeof(WindowPreview), true);
    public bool IsTileVisible
    {
        get => (bool)GetValue(IsTileVisibleProperty);
        set => SetValue(IsTileVisibleProperty, value);
    }
    // AI Agent Generated(for Enrico): give the page explicit control over native thumbnail lifetime.
    public static readonly BindableProperty IsPreviewActiveProperty = BindableProperty.Create(
        nameof(IsPreviewActive), typeof(bool), typeof(WindowPreview), true);
    public bool IsPreviewActive
    {
        get => (bool)GetValue(IsPreviewActiveProperty);
        set => SetValue(IsPreviewActiveProperty, value);
    }

    public static readonly BindableProperty WindowHandleProperty = BindableProperty.Create(
        nameof(WindowHandle), typeof(nint), typeof(WindowPreview), (nint)0);

    public nint WindowHandle
    {
        // AI Agent Generated(for Enrico): bind the preview to the selected native window.
        get => (nint)GetValue(WindowHandleProperty);
        set => SetValue(WindowHandleProperty, value);
    }
}
