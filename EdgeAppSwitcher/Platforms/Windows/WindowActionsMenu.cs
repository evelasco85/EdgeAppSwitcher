namespace EdgeAppSwitcher.Platforms.Windows;

// AI Agent Generated(for Enrico): anchor a native contextual action menu to the tile's kebab button.
internal static class WindowActionsMenu
{
    // AI Agent Generated(for Enrico): retain active flyouts until their close events have been cleaned up.
    private static readonly HashSet<Microsoft.UI.Xaml.Controls.MenuFlyout> OpenMenus = [];

    internal static Task<bool> ShowSettingsAsync(Button anchor, bool hideUnused, Action<bool> setHideUnused)
    {
        // AI Agent Generated(for Enrico): expose Profiles plus a native checkable session-only sidebar preference.
        if (anchor.Handler?.PlatformView is not Microsoft.UI.Xaml.FrameworkElement native)
            throw new InvalidOperationException("The Settings button is not ready.");
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var profilesSelected = false;
        var menu = new Microsoft.UI.Xaml.Controls.MenuFlyout();
        var profiles = new Microsoft.UI.Xaml.Controls.MenuFlyoutItem { Text = "Profiles" };
        var hide = new Microsoft.UI.Xaml.Controls.ToggleMenuFlyoutItem
        {
            Text = "Hide un-utilized menu/sub-menu items (Window Tiles Count = 0)", IsChecked = hideUnused
        };
        void Profiles(object sender, Microsoft.UI.Xaml.RoutedEventArgs args)
        {
            // AI Agent Generated(for Enrico): open Profiles only after the contextual flyout closes.
            profilesSelected = true;
        }
        void HideUnused(object sender, Microsoft.UI.Xaml.RoutedEventArgs args)
        {
            // AI Agent Generated(for Enrico): apply the check state without touching profile visibility flags.
            setHideUnused(hide.IsChecked);
        }
        void Closed(object? sender, object args)
        {
            // AI Agent Generated(for Enrico): detach native event handlers deterministically.
            profiles.Click -= Profiles;
            hide.Click -= HideUnused;
            menu.Closed -= Closed;
            OpenMenus.Remove(menu);
            completion.TrySetResult(profilesSelected);
        }
        profiles.Click += Profiles;
        hide.Click += HideUnused;
        menu.Items.Add(profiles);
        menu.Items.Add(hide);
        menu.Closed += Closed;
        OpenMenus.Add(menu);
        try { menu.ShowAt(native); }
        catch { Closed(null, EventArgs.Empty); throw; }
        return completion.Task;
    }
    internal static Task<bool> ShowAsync(Button anchor)
    {
        // AI Agent Generated(for Enrico): finish only after the flyout closes so the mapping modal opens without overlap.
        if (anchor.Handler?.PlatformView is not Microsoft.UI.Xaml.FrameworkElement native)
            throw new InvalidOperationException("The window action button is not ready.");
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var selected = false;
        var menu = new Microsoft.UI.Xaml.Controls.MenuFlyout();
        var map = new Microsoft.UI.Xaml.Controls.MenuFlyoutItem { Text = "Map to Menu and/or Sub-menu" };
        void Selected(object sender, Microsoft.UI.Xaml.RoutedEventArgs args)
        {
            // AI Agent Generated(for Enrico): record the action without retaining the window after flyout dismissal.
            selected = true;
        }
        void Closed(object? sender, object args)
        {
            // AI Agent Generated(for Enrico): detach WinRT event delegates on the UI thread instead of leaving them to finalization.
            map.Click -= Selected;
            menu.Closed -= Closed;
            OpenMenus.Remove(menu);
            completion.TrySetResult(selected);
        }
        map.Click += Selected;
        menu.Items.Add(map);
        menu.Closed += Closed;
        OpenMenus.Add(menu);
        try { menu.ShowAt(native); }
        catch { Closed(null, EventArgs.Empty); throw; }
        return completion.Task;
    }

    internal static void CloseAll()
    {
        // AI Agent Generated(for Enrico): dismiss remaining flyouts while their owning UI dispatcher still exists.
        foreach (var menu in OpenMenus.ToArray()) menu.Hide();
    }
}
