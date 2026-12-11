# ADR-001: .NET MAUI UI with isolated Win32 window-management service

- Status: Accepted
- Date: 2026-09-30
- Project: Edge App Switcher
- Milestone: v0.1 PoC

## Context
The application is intended to run as a standalone touch-first window switcher on a Corsair XENEON EDGE operating in Windows Display Mode. Its essential job is to enumerate normal desktop windows, group them by application, and activate/cycle a selected application's windows while the switcher remains on the secondary display.

## Decision
Use .NET MAUI for the application UI and lifecycle, targeting Windows. Put native desktop-window functionality behind `IWindowService`, with the implementation under `Platforms/Windows` using Win32 interop.

The first milestone has no direct XENEON/iCUE dependency. The EDGE is treated as an ordinary Windows display. Users position the MAUI window on that display themselves.

v0.1 groups visible titled top-level windows by process name. A tap requests activation of the next window in that group, wrapping at the end.

## Rationale
- MAUI matches the requested technology and provides a touch-friendly XAML UI.
- Win32 remains the authoritative Windows mechanism for enumerating and activating arbitrary desktop windows.
- Separating the native service prevents platform-specific calls from leaking into the view model/UI.
- Avoiding an iCUE/XENEON dependency makes development possible with any monitor and reduces hardware coupling.
- Deferring DWM thumbnails, icons, automatic display placement, hooks, and gestures keeps v0.1 focused on validating foreground switching from a persistent secondary-display UI.

## Consequences
### Positive
- UI can evolve independently from Windows interop.
- Native activation behavior can be replaced or hardened without rewriting the MAUI layer.
- Future remote/controller front ends could reuse higher-level concepts.
- XENEON hardware is not required for development.

### Negative / risks
- `SetForegroundWindow` is subject to Windows foreground-activation restrictions and may fail in some circumstances.
- Process-name grouping is only an approximation of application identity.
- Some shell/UWP/packaged applications may need specialized grouping or activation logic.
- MAUI is heavier than a minimal Win32/WPF host for a Windows-only utility.

## Deferred decisions
- Robust foreground activation fallback strategy.
- Application identity/grouping rules and user overrides.
- Automatic refresh via WinEvent hooks instead of polling.
- Full-screen/kiosk presentation and persistence.
- Gestures, favorites, ordering, exclusions, and profiles.

## Follow-up: icons, previews, tracking and placement

Application icons are loaded from executable shell thumbnails through `IWindowService`. Unavailable icons retain a generic UI placeholder. The Windows preview handler owns a DWM thumbnail for each retained tile and follows its clipped viewport in physical pixels. Temporary filtering, unloading, and modal suspension hide the registration without unregistering it. Registrations are released on source replacement/closure, handler disconnect, or application shutdown. Tapping selects which window is previewed.

The page polls window enumeration every two seconds and performs enumeration off the UI thread. Refresh requests do not overlap; the page stops its timer when it disappears.

Startup placement prefers XENEON/EDGE names from Windows display metadata and EDID, then the smallest secondary work area. It uses monitor work-area coordinates and maximizes the window. Ordinary single-display setups retain default placement. Hardware is still optional; hot-plug relocation and persistent placement preferences remain deferred.

## Follow-up: individual-window overview

The current UI supersedes the initial application grouping and tap-cycling behavior. `IWindowService.GetWindows` returns individual taskbar-eligible window records in most-recently-activated order. Each tile represents one `(Handle, ProcessId)` identity, shows its title and live preview, and activates that exact window. Activation checks the handle's current owning process before restoring or requesting foreground activation.

Eligibility excludes hidden, cloaked, tool, owned helper and shell windows using standard window styles and DWM visibility. An explicit application-window style overrides ordinary ownership; minimized taskbar windows remain eligible. Explorer's private button list and pinned launchers are not enumerated. Foreground hooks observe actual activation order while the page is visible, are removed on page disappearance/window destruction, and fall back to foreground polling if unavailable. Initial unobserved windows use current Z order; history is session-local.

Automatic refresh preserves surviving tile instances and updates changed titles without re-registering their previews. Icons are shared per active process. The grid adjusts its column count to the page width and scrolls vertically; buttons provide touch and keyboard activation. The last successfully activated tile is highlighted, and activation failures are reported in the header.

The overview uses a retained visual grid rather than a recycling CollectionView. It observes the complete live-window collection and a separate visible subset, creates each tile view once per live identity, and coalesces filter changes into a single dispatcher layout. Filtered views stay attached but collapsed, with their DWM output explicitly hidden. This avoids native preview recreation on menu switches at the cost of retaining controls and thumbnail resources for all open windows. Closing a window removes its cached view and disconnects its preview handler.

This is an overview inside the application, rather than a replacement for the Windows shell's Task View. Virtual-desktop controls are outside this change's scope.
