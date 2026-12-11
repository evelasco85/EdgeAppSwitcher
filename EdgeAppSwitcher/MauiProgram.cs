using EdgeAppSwitcher.Services;
using EdgeAppSwitcher.ViewModels;
using EdgeAppSwitcher.Views;
using Microsoft.Maui.LifecycleEvents;

namespace EdgeAppSwitcher;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        // AI Agent Generated(for Enrico): register native preview rendering and startup placement.
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
#if WINDOWS
        builder.Services.AddSingleton<IWindowService, Platforms.Windows.WindowsWindowService>();
        builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<WindowPreview, Platforms.Windows.WindowPreviewHandler>());
        builder.ConfigureLifecycleEvents(events => events.AddWindows(windows =>
            windows.OnWindowCreated(window => Platforms.Windows.DisplayPlacement.Place(window))));
#endif
        builder.Services.AddSingleton<AppSwitcherViewModel>();
        builder.Services.AddSingleton<MainPage>();
        return builder.Build();
    }
}
