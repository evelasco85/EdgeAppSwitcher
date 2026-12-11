using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace EdgeAppSwitcher.Models;

// AI Agent Generated(for Enrico): one persistent overview tile per native window.
public sealed class WindowTile : INotifyPropertyChanged
{
    private WindowInfo _window;
    private ImageSource? _icon;
    private bool _isSelected;
    // AI Agent Generated(for Enrico): hide native previews immediately when their retained tile is filtered out.
    private bool _isInOverview = true;
    public bool IsInOverview
    {
        get => _isInOverview;
        set { if (_isInOverview == value) return; _isInOverview = value; Notify(); }
    }
    // AI Agent Generated(for Enrico): associations live only with this window tile and are isolated by profile identity.
    private readonly Dictionary<Guid, HashSet<string>> _menuMappings = [];
    // AI Agent Generated(for Enrico): keep per-profile window labels in memory alongside associations.
    private readonly Dictionary<Guid, string> _optionalLabels = [];
    public string OptionalLabel => _mappingProfile is Guid id ? GetOptionalLabel(id) : string.Empty;
    public bool HasOptionalLabel => !string.IsNullOrWhiteSpace(OptionalLabel);

    public string GetOptionalLabel(Guid profileId)
    {
        // AI Agent Generated(for Enrico): editing a label never exposes mutable committed state.
        return _optionalLabels.GetValueOrDefault(profileId, string.Empty);
    }
    // AI Agent Generated(for Enrico): show mapping state for the active profile rather than another profile's selections.
    private Guid? _mappingProfile;
    public bool HasMenuMapping => _mappingProfile is Guid id && _menuMappings.TryGetValue(id, out var targets) && targets.Count > 0;

    public void SetMappingProfile(Guid? profileId)
    {
        // AI Agent Generated(for Enrico): refresh the kebab border when the user changes profiles.
        if (_mappingProfile == profileId) return;
        _mappingProfile = profileId;
        Notify(nameof(HasMenuMapping));
        Notify(nameof(OptionalLabel));
        Notify(nameof(HasOptionalLabel));
    }

    public HashSet<string> GetMenuMappings(Guid profileId)
    {
        // AI Agent Generated(for Enrico): return a detached selection so Cancel cannot alter committed mappings.
        return _menuMappings.TryGetValue(profileId, out var ids) ? new HashSet<string>(ids) : [];
    }

    public void InvalidateMenuMappings(Guid profileId, IReadOnlySet<string> validIds)
    {
        // AI Agent Generated(for Enrico): discard deleted targets without touching labels or another profile's mappings.
        if (!_menuMappings.TryGetValue(profileId, out var targets)) return;
        if (targets.RemoveWhere(id => !validIds.Contains(id)) == 0) return;
        Notify(nameof(HasMenuMapping));
    }

    public void SetMenuMappings(Guid profileId, IEnumerable<string> itemIds, string? optionalLabel = null)
    {
        // AI Agent Generated(for Enrico): copy committed selections without writing any profile or settings file.
        _menuMappings[profileId] = itemIds.ToHashSet();
        _optionalLabels[profileId] = optionalLabel?.Trim() ?? string.Empty;
        Notify(nameof(HasMenuMapping));
        Notify(nameof(OptionalLabel));
        Notify(nameof(HasOptionalLabel));
    }
    public WindowInfo Window => _window;
    public nint Handle => _window.Handle;
    public string Title => _window.Title;
    public string ProcessName => _window.ProcessName;
    public event PropertyChangedEventHandler? PropertyChanged;

    public WindowTile(WindowInfo window)
    {
        // AI Agent Generated(for Enrico): retain the identity used by direct activation and preview binding.
        _window = window;
    }

    public ImageSource? Icon
    {
        // AI Agent Generated(for Enrico): publish asynchronous icon loading to the overview.
        get => _icon;
        set { _icon = value; Notify(); Notify(nameof(HasNoIcon)); }
    }

    public bool HasNoIcon => Icon is null;

    public bool IsSelected
    {
        // AI Agent Generated(for Enrico): highlight the last successfully activated window.
        get => _isSelected;
        set { if (_isSelected == value) return; _isSelected = value; Notify(); }
    }

    public void UpdateWindow(WindowInfo window)
    {
        // AI Agent Generated(for Enrico): update renamed windows without replacing their native previews.
        if (_window == window) return;
        _window = window;
        Notify(nameof(Window));
        Notify(nameof(Title));
        Notify(nameof(ProcessName));
    }

    private void Notify([CallerMemberName] string? name = null)
    {
        // AI Agent Generated(for Enrico): notify MAUI bindings on the view-model dispatcher context.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
