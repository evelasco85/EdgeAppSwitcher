using System.Runtime.InteropServices;
using EdgeAppSwitcher.Views;
using Microsoft.UI.Windowing;

namespace EdgeAppSwitcher.Platforms.Windows;

// AI Agent Generated(for Enrico): host the editor in a separate owned window with true owner modality.
internal static class MenuEditorWindow
{
    // AI Agent Generated(for Enrico): keep Windows owner and input management in the platform layer.
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnableWindow(nint window, bool enabled);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern nint SetWindowLongPtr(nint window, int index, nint value);

    internal static Task ShowAsync(Microsoft.Maui.Controls.Window owner, ContentPage page)
    {
        // AI Agent Generated(for Enrico): disable the owner until the editor explicitly saves or cancels.
        // AI Agent Generated(for Enrico): reuse the native modal lifecycle for settings and menu forms.
        var editor = (IModalForm)page;
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // AI Agent Generated(for Enrico): give menu editor rows enough default space to keep controls on one line.
        var desiredWidth = page is MenuEditorPage ? 1100 : 900;
        var modal = new Microsoft.Maui.Controls.Window(page) { Title = page.Title, Width = desiredWidth, Height = 650 };
        var ownerNative = (Microsoft.UI.Xaml.Window)owner.Handler!.PlatformView!;
        var ownerHandle = WinRT.Interop.WindowNative.GetWindowHandle(ownerNative);
        var accepted = false;
        // AI Agent Generated(for Enrico): serialize native closing and defer it beyond input/Closing event dispatch.
        var closeQueued = false;
        AppWindow? appWindow = null;
        editor.CloseRequested = () =>
        {
            // AI Agent Generated(for Enrico): allow an accepted Save and Exit or Cancel to close the native form.
            if (closeQueued) return;
            closeQueued = true;
            ownerNative.DispatcherQueue.TryEnqueue(() =>
            {
                // AI Agent Generated(for Enrico): avoid recursively destroying a window during AppWindow.Closing.
                try
                {
                    accepted = true;
                    EnableWindow(ownerHandle, true);
                    Application.Current!.CloseWindow(modal);
                }
                catch (Exception ex)
                {
                    // AI Agent Generated(for Enrico): surface close failures to the caller rather than an async-void crash.
                    EnableWindow(ownerHandle, true);
                    completion.TrySetException(ex);
                }
            });
        };
        modal.Created += (_, _) =>
        {
            // AI Agent Generated(for Enrico): establish native ownership and center the form within the owner's display.
            var native = (Microsoft.UI.Xaml.Window)modal.Handler!.PlatformView!;
            var handle = WinRT.Interop.WindowNative.GetWindowHandle(native);
            SetWindowLongPtr(handle, -8, ownerHandle);
            appWindow = native.AppWindow;
            if (appWindow.Presenter is OverlappedPresenter presenter)
            {
                // AI Agent Generated(for Enrico): undo any startup maximization before sizing the modal form.
                presenter.Restore();
                presenter.IsMaximizable = false;
                presenter.IsMinimizable = false;
            }
            var area = DisplayArea.GetFromWindowId(ownerNative.AppWindow.Id, DisplayAreaFallback.Nearest).WorkArea;
            var width = Math.Min((int)(desiredWidth * (ownerNative.Content.XamlRoot?.RasterizationScale ?? 1)), area.Width);
            var height = Math.Min(650, area.Height);
            appWindow.MoveAndResize(new global::Windows.Graphics.RectInt32(area.X + (area.Width - width) / 2,
                area.Y + (area.Height - height) / 2, width, height));
            appWindow.Closing += Closing;
            EnableWindow(ownerHandle, false);
            // AI Agent Generated(for Enrico): MAUI activates new windows; avoid a second activation during Created.
        };
        void Closing(AppWindow sender, AppWindowClosingEventArgs args)
        {
            // AI Agent Generated(for Enrico): route the title-bar X and Alt+F4 through Cancel and its dirty warning.
            if (accepted) return;
            args.Cancel = true;
            // AI Agent Generated(for Enrico): leave the native Closing event before confirming or closing again.
            ownerNative.DispatcherQueue.TryEnqueue(async () =>
            {
                // AI Agent Generated(for Enrico): contain asynchronous cancellation errors at the native event boundary.
                try { await editor.CancelAsync(); }
                catch (Exception ex) { completion.TrySetException(ex); }
            });
        }
        modal.Destroying += (_, _) =>
        {
            // AI Agent Generated(for Enrico): always restore the owner and release modal references.
            if (appWindow is not null) appWindow.Closing -= Closing;
            editor.CloseRequested = null;
            // AI Agent Generated(for Enrico): restore owner input only after native destruction and deactivation finish.
            ownerNative.DispatcherQueue.TryEnqueue(() =>
            {
                // AI Agent Generated(for Enrico): let Windows choose foreground activation instead of forcing MAUI reentrancy.
                EnableWindow(ownerHandle, true);
                completion.TrySetResult();
            });
        };
        try { Application.Current!.OpenWindow(modal); }
        catch
        {
            // AI Agent Generated(for Enrico): do not leave the owner disabled after a failed window creation.
            EnableWindow(ownerHandle, true);
            editor.CloseRequested = null;
            throw;
        }
        return completion.Task;
    }
}
