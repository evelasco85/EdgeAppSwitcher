# Repository Guidelines

## Project Structure & Module Organization

`EdgeAppSwitcher.sln` contains a Windows-only .NET MAUI application in `EdgeAppSwitcher/`. `Views/` holds XAML pages and code-behind; `ViewModels/` coordinates UI commands; `Models/` represents windows and application groups. `Services/IWindowService.cs` defines the window-management boundary. Keep Win32 interop and its implementation in `Platforms/Windows/`.

Read `README.md` for application behavior and `ADR-001-MAUI-Win32-Architecture.md` for architectural decisions. No dedicated test project or asset directory currently exists.

## Build, Test, and Development Commands

Use Windows with .NET 9 and the MAUI workload. The project targets `net9.0-windows10.0.19041.0`; the README's earlier .NET 10 instructions are outdated.

- `dotnet restore EdgeAppSwitcher.sln`: restore package dependencies.
- `dotnet build EdgeAppSwitcher.sln -c Debug`: compile the application.
- For local execution, open the solution in Visual Studio 2022 17.14.x, select Windows Machine, and run.

The application runs unpackaged. Any Windows monitor can be used for development.

## Coding Style & Naming Conventions

Follow existing C# conventions: four-space indentation, file-scoped namespaces, PascalCase for types and public members, camelCase for parameters and locals, and `_camelCase` for private fields. Prefix interfaces with `I`. Nullable reference types and implicit usings are enabled.

Match surrounding XAML formatting. Keep native calls behind `IWindowService`. No repository-specific formatter or lint configuration is present.

## Testing Guidelines

No automated testing framework or coverage threshold is configured. Build changes and manually verify refresh, process grouping, window counts, repeated-tap cycling, minimized-window restoration, and exclusion of the switcher itself. Windows may restrict foreground activation.

For UI changes, check layout and touch targets on a secondary display.

## Commit & Pull Request Guidelines

Git history contains only `: Initial implementation`, so no established commit convention exists. Use concise, imperative subjects describing the change.

Pull requests should describe behavior changes, include build and manual-validation results, link relevant issues when available, and provide screenshots for UI changes. Update the README or architecture decision record when behavior or architectural decisions change.

## Hierarchy Override Directives

**Before generating any code, always refer to `E:\TFG\Git\Directives-AiAgents\Programming\Directive_Enrico.md` and its hierarchy of overrides first.** The hierarchy contains coding standards and conventions that all generated code must follow. If a relevant hierarchy exists, consult it before writing any code. Otherwise, display a prompt that no hierarchy exists. And if there are hierarchy override conflicts found, then simply display a message that there is/are conflict(s). After completing, do the rest of the instructions remaining in this file.