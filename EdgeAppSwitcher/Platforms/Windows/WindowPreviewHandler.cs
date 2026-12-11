using EdgeAppSwitcher.Views;
using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using NativeGrid = Microsoft.UI.Xaml.Controls.Grid;

namespace EdgeAppSwitcher.Platforms.Windows;

// AI Agent Generated(for Enrico): own DWM registration for each realized preview tile.
public sealed class WindowPreviewHandler : ViewHandler<WindowPreview, NativeGrid>
{
    private nint _thumbnail;
    // AI Agent Generated(for Enrico): retain DWM registrations while filtering or modal dialogs temporarily hide previews.
    private nint _sourceHandle;
    private nint _hostHandle;
    // AI Agent Generated(for Enrico): track realized handlers for deterministic UI-thread shutdown.
    private static readonly HashSet<WindowPreviewHandler> Connected = [];
    private bool _shuttingDown;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    public static readonly IPropertyMapper<WindowPreview, WindowPreviewHandler> PreviewMapper =
        new PropertyMapper<WindowPreview, WindowPreviewHandler>(ViewMapper)
        {
            // AI Agent Generated(for Enrico): release thumbnails immediately when a modal hides the overview.
            [nameof(WindowPreview.WindowHandle)] = MapWindow,
            [nameof(WindowPreview.IsPreviewActive)] = MapVisibility,
            [nameof(WindowPreview.IsTileVisible)] = MapVisibility
        };

    public WindowPreviewHandler() : base(PreviewMapper)
    {
        // AI Agent Generated(for Enrico): update geometry without capturing or encoding screenshots.
    }

    protected override NativeGrid CreatePlatformView()
    {
        // AI Agent Generated(for Enrico): leave touch handling to the parent application tile.
        return new NativeGrid { IsHitTestVisible = false };
    }

    protected override void ConnectHandler(NativeGrid platformView)
    {
        // AI Agent Generated(for Enrico): attach only while this tile is realized.
        base.ConnectHandler(platformView);
        _shuttingDown = false;
        Connected.Add(this);
        _timer.Tick += Tick;
        platformView.Loaded += Loaded;
        platformView.Unloaded += Unloaded;
        platformView.LayoutUpdated += LayoutUpdated;
    }

    protected override void DisconnectHandler(NativeGrid platformView)
    {
        // AI Agent Generated(for Enrico): release native resources when the handler is detached.
        platformView.Loaded -= Loaded;
        platformView.Unloaded -= Unloaded;
        platformView.LayoutUpdated -= LayoutUpdated;
        _timer.Stop();
        _timer.Tick -= Tick;
        Connected.Remove(this);
        Release();
        base.DisconnectHandler(platformView);
    }

    private static void MapWindow(WindowPreviewHandler handler, WindowPreview view)
    {
        // AI Agent Generated(for Enrico): replace a registration only if the actual source window changes.
        if (handler._sourceHandle != view.WindowHandle) handler.Release();
        if (handler.PlatformView.IsLoaded) handler.Update();
    }

    private static void MapVisibility(WindowPreviewHandler handler, WindowPreview view)
    {
        // AI Agent Generated(for Enrico): hide existing thumbnails without recreating registrations when they become visible again.
        if (!view.IsPreviewActive || !view.IsTileVisible) handler.Hide();
        else if (handler.PlatformView.IsLoaded) handler.Update();
    }

    private void Loaded(object sender, RoutedEventArgs args)
    {
        // AI Agent Generated(for Enrico): start tracking after the native view has its XamlRoot.
        if (_shuttingDown) return;
        _timer.Start();
        Update();
    }

    private void Unloaded(object sender, RoutedEventArgs args)
    {
        // AI Agent Generated(for Enrico): hide previews when scrolling recycles the tile.
        _timer.Stop();
        Hide();
    }

    private void Tick(object? sender, object args)
    {
        // AI Agent Generated(for Enrico): follow scrolling, resizing, DPI and window lifetime.
        Update();
    }

    private void LayoutUpdated(object? sender, object args)
    {
        // AI Agent Generated(for Enrico): follow viewport layout immediately during scrolling and resize.
        Update();
    }

    private void Release()
    {
        // AI Agent Generated(for Enrico): unregister exactly once for every successful registration.
        if (_thumbnail != 0) DesktopNative.DwmUnregisterThumbnail(_thumbnail);
        _thumbnail = 0;
        _sourceHandle = 0;
        _hostHandle = 0;
    }

    private void Hide()
    {
        // AI Agent Generated(for Enrico): keep the compositor source warm while removing it from the destination window.
        if (_thumbnail == 0) return;
        var hidden = new DesktopNative.ThumbnailProperties { Flags = 8, Visible = false };
        if (DesktopNative.DwmUpdateThumbnailProperties(_thumbnail, ref hidden) < 0) Release();
    }

    private void Update()
    {
        // AI Agent Generated(for Enrico): never touch WinRT layout objects once window teardown has begun.
        if (_shuttingDown) return;
        // AI Agent Generated(for Enrico): prevent DWM from compositing background thumbnails over a modal page.
        if (!VirtualView.IsPreviewActive || !VirtualView.IsTileVisible) { Hide(); return; }
        // AI Agent Generated(for Enrico): position a live thumbnail in clipped physical client coordinates.
        if (!PlatformView.IsLoaded) return;
        var root = PlatformView.XamlRoot;
        if (root?.Content is not UIElement content || VirtualView.WindowHandle == 0) return;
        if (!DesktopNative.IsWindow(VirtualView.WindowHandle)) { Release(); return; }
        var host = Microsoft.Maui.Controls.Application.Current?.Windows
            .Select(w => w.Handler?.PlatformView).OfType<Microsoft.UI.Xaml.Window>()
            .FirstOrDefault(w => w.Content?.XamlRoot == root);
        if (host is null) return;
        var destination = WinRT.Interop.WindowNative.GetWindowHandle(host);
        if (_thumbnail != 0 && (_sourceHandle != VirtualView.WindowHandle || _hostHandle != destination)) Release();
        if (_thumbnail == 0 && DesktopNative.DwmRegisterThumbnail(
            destination, VirtualView.WindowHandle, out _thumbnail) < 0)
        {
            _thumbnail = 0;
            return;
        }
        _sourceHandle = VirtualView.WindowHandle;
        _hostHandle = destination;
        var origin = PlatformView.TransformToVisual(content).TransformPoint(new global::Windows.Foundation.Point());
        var bounds = new global::Windows.Foundation.Rect(origin.X, origin.Y, PlatformView.ActualWidth, PlatformView.ActualHeight);
        var clip = new global::Windows.Foundation.Rect(0, 0, root.Size.Width, root.Size.Height);
        for (var parent = VisualTreeHelper.GetParent(PlatformView); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is ScrollViewer scroll)
            {
                var point = scroll.TransformToVisual(content).TransformPoint(new global::Windows.Foundation.Point());
                clip.Intersect(new global::Windows.Foundation.Rect(point.X, point.Y, scroll.ActualWidth, scroll.ActualHeight));
            }
        }
        var properties = new DesktopNative.ThumbnailProperties { Flags = 1 | 2 | 4 | 8 | 16, Opacity = 255, ClientOnly = false };
        if (DesktopNative.DwmQueryThumbnailSourceSize(_thumbnail, out var size) >= 0 && size.Width > 0 && size.Height > 0 && bounds.Width > 0 && bounds.Height > 0)
        {
            var fit = Math.Min(bounds.Width / size.Width, bounds.Height / size.Height);
            var fitted = new global::Windows.Foundation.Rect(bounds.X + (bounds.Width - size.Width * fit) / 2,
                bounds.Y + (bounds.Height - size.Height * fit) / 2, size.Width * fit, size.Height * fit);
            var visible = fitted;
            visible.Intersect(clip);
            if (!visible.IsEmpty && visible.Width > 0 && visible.Height > 0)
            {
                var scale = root.RasterizationScale;
                properties.Visible = true;
                properties.Destination = new DesktopNative.Rect
                {
                    Left = (int)(visible.Left * scale), Top = (int)(visible.Top * scale),
                    Right = (int)(visible.Right * scale), Bottom = (int)(visible.Bottom * scale)
                };
                properties.Source = new DesktopNative.Rect
                {
                    Left = (int)((visible.Left - fitted.Left) / fit), Top = (int)((visible.Top - fitted.Top) / fit),
                    Right = (int)((visible.Right - fitted.Left) / fit), Bottom = (int)((visible.Bottom - fitted.Top) / fit)
                };
            }
        }
        if (DesktopNative.DwmUpdateThumbnailProperties(_thumbnail, ref properties) < 0) Release();
    }

    internal static void Shutdown()
    {
        // AI Agent Generated(for Enrico): release thumbnail registrations and native timer callbacks before WinUI shuts down.
        foreach (var handler in Connected.ToArray())
        {
            handler._shuttingDown = true;
            handler._timer.Stop();
            handler._timer.Tick -= handler.Tick;
            handler.Release();
            handler.PlatformView.Loaded -= handler.Loaded;
            handler.PlatformView.Unloaded -= handler.Unloaded;
            handler.PlatformView.LayoutUpdated -= handler.LayoutUpdated;
        }
        Connected.Clear();
    }
}
