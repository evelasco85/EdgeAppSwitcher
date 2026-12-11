namespace EdgeAppSwitcher.Platforms.Windows;

// AI Agent Generated(for Enrico): own the import picker with the settings popup rather than its disabled parent.
internal static class ProfileFilePicker
{
    internal static async Task<string?> SaveAsync(Microsoft.Maui.Controls.Window owner, string suggestedName)
    {
        // AI Agent Generated(for Enrico): let the user choose a folder and filename with native overwrite confirmation.
        var picker = new global::Windows.Storage.Pickers.FileSavePicker { SuggestedFileName = suggestedName };
        picker.FileTypeChoices.Add("Profile JSON", new List<string> { ".json" });
        var native = (Microsoft.UI.Xaml.Window)owner.Handler!.PlatformView!;
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(native));
        return (await picker.PickSaveFileAsync())?.Path;
    }

    internal static async Task<string?> PickAsync(Microsoft.Maui.Controls.Window owner)
    {
        // AI Agent Generated(for Enrico): allow users to browse for portable JSON profile files.
        var picker = new global::Windows.Storage.Pickers.FileOpenPicker();
        picker.FileTypeFilter.Add(".json");
        var native = (Microsoft.UI.Xaml.Window)owner.Handler!.PlatformView!;
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(native));
        return (await picker.PickSingleFileAsync())?.Path;
    }
}
