using System.Collections.Specialized;
using EdgeAppSwitcher.Models;

namespace EdgeAppSwitcher.Views;

// AI Agent Generated(for Enrico): retain one visual per live window so filtering does not recycle native previews.
public sealed class WindowOverview : ContentView
{
    public static readonly BindableProperty ItemsSourceProperty = BindableProperty.Create(nameof(ItemsSource), typeof(IEnumerable<WindowTile>), typeof(WindowOverview), null, propertyChanged: SourceChanged);
    public static readonly BindableProperty VisibleItemsProperty = BindableProperty.Create(nameof(VisibleItems), typeof(IEnumerable<WindowTile>), typeof(WindowOverview), null, propertyChanged: SourceChanged);
    public static readonly BindableProperty ItemTemplateProperty = BindableProperty.Create(nameof(ItemTemplate), typeof(DataTemplate), typeof(WindowOverview), null, propertyChanged: QueueChanged);
    public static readonly BindableProperty EmptyViewProperty = BindableProperty.Create(nameof(EmptyView), typeof(View), typeof(WindowOverview), null, propertyChanged: QueueChanged);
    public static readonly BindableProperty SpanProperty = BindableProperty.Create(nameof(Span), typeof(int), typeof(WindowOverview), 1, propertyChanged: QueueChanged);
    public IEnumerable<WindowTile>? ItemsSource { get => (IEnumerable<WindowTile>?)GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public IEnumerable<WindowTile>? VisibleItems { get => (IEnumerable<WindowTile>?)GetValue(VisibleItemsProperty); set => SetValue(VisibleItemsProperty, value); }
    public DataTemplate? ItemTemplate { get => (DataTemplate?)GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public View? EmptyView { get => (View?)GetValue(EmptyViewProperty); set => SetValue(EmptyViewProperty, value); }
    public int Span { get => (int)GetValue(SpanProperty); set => SetValue(SpanProperty, value); }
    private readonly Grid _tiles = new() { RowSpacing = 12, ColumnSpacing = 12 };
    private readonly Grid _surface = new();
    private readonly Dictionary<WindowTile, View> _views = [];
    private bool _queued;

    public WindowOverview()
    {
        // AI Agent Generated(for Enrico): keep cached views in a single scrolling native visual tree for their full window lifetime.
        _surface.Add(new ScrollView { Content = _tiles, VerticalScrollBarVisibility = ScrollBarVisibility.Always });
        Content = _surface;
        Loaded += (_, _) => QueueLayout();
    }

    private static void SourceChanged(BindableObject bindable, object oldValue, object newValue)
    {
        // AI Agent Generated(for Enrico): observe enumeration and filter collections without replacing their visual children.
        var overview = (WindowOverview)bindable;
        if (oldValue is INotifyCollectionChanged oldSource) oldSource.CollectionChanged -= overview.CollectionChanged;
        if (newValue is INotifyCollectionChanged newSource) newSource.CollectionChanged += overview.CollectionChanged;
        overview.QueueLayout();
    }

    private static void QueueChanged(BindableObject bindable, object oldValue, object newValue)
    {
        // AI Agent Generated(for Enrico): reuse views when the template's initial setup or column count changes.
        ((WindowOverview)bindable).QueueLayout();
    }

    private void CollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        // AI Agent Generated(for Enrico): coalesce a filter's individual collection edits into one layout operation.
        QueueLayout();
    }

    private void QueueLayout()
    {
        // AI Agent Generated(for Enrico): defer until all related menu/filter notifications have reached the UI thread.
        if (_queued) return;
        _queued = true;
        Dispatcher.Dispatch(() => { _queued = false; Synchronize(); });
    }

    private void Synchronize()
    {
        // AI Agent Generated(for Enrico): create views only for new windows and remove them only when windows actually close.
        if (ItemTemplate is null) return;
        var all = ItemsSource?.ToHashSet() ?? [];
        var visible = (VisibleItems ?? []).Where(all.Contains).ToList();
        var positions = visible.Select((tile, index) => (tile, index)).ToDictionary(p => p.tile, p => p.index);
        foreach (var stale in _views.Keys.Where(tile => !all.Contains(tile)).ToArray())
        {
            var view = _views[stale];
            stale.IsInOverview = false;
            _tiles.Remove(view);
            view.BindingContext = null;
            ReleasePreviews(view);
            _views.Remove(stale);
        }
        var columns = Math.Max(1, Span);
        while (_tiles.ColumnDefinitions.Count > columns) _tiles.ColumnDefinitions.RemoveAt(_tiles.ColumnDefinitions.Count - 1);
        while (_tiles.ColumnDefinitions.Count < columns) _tiles.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        var rows = (visible.Count + columns - 1) / columns;
        while (_tiles.RowDefinitions.Count > rows) _tiles.RowDefinitions.RemoveAt(_tiles.RowDefinitions.Count - 1);
        while (_tiles.RowDefinitions.Count < rows) _tiles.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        foreach (var tile in all)
        {
            if (!_views.TryGetValue(tile, out var view))
            {
                view = (View)ItemTemplate.CreateContent();
                view.BindingContext = tile;
                view.IsVisible = positions.ContainsKey(tile);
                _views.Add(tile, view);
                _tiles.Add(view);
            }
            var shown = positions.TryGetValue(tile, out var index);
            if (!shown) { tile.IsInOverview = false; view.IsVisible = false; }
            Grid.SetRow(view, shown ? index / columns : 0);
            Grid.SetColumn(view, shown ? index % columns : 0);
            if (shown) { view.IsVisible = true; tile.IsInOverview = true; }
        }
        _tiles.IsVisible = visible.Count > 0;
        if (EmptyView is not null)
        {
            if (!_surface.Children.Contains(EmptyView)) _surface.Add(EmptyView);
            EmptyView.IsVisible = visible.Count == 0;
        }
    }

    private static void ReleasePreviews(IVisualTreeElement element)
    {
        // AI Agent Generated(for Enrico): release cached native registrations only when the source window actually disappears.
        foreach (var child in element.GetVisualChildren()) ReleasePreviews(child);
        if (element is WindowPreview preview) preview.Handler?.DisconnectHandler();
    }
}
