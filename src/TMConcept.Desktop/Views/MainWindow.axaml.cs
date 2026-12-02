using System.ComponentModel;
using Avalonia.Controls;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Views;

/// <summary>
/// The main window: the app bar (spending pill, page tabs, profile, report, settings), the current page and the activity log at the bottom
/// (<see cref="ShellViewModel"/>). Opens at 1280×720. Below <see cref="NarrowWidth"/> the window gets the "narrow" class: the app
/// name and the Settings title hide (the gear stays), the profile selector narrows and the tabs move closer, so every tab title still fits
/// down to the minimum width (1024). The pages live in one panel (0.1.82, B7): a page's view is built the first time it is shown and stays;
/// a tab switch only makes another one visible, so its layout and styles are not built again ("page.X.rendered" in the log).
/// </summary>
public sealed partial class MainWindow : WindowBase
{
    /// <summary>Below this width the app bar compacts.</summary>
    public const double NarrowWidth = 1150;

    private readonly Dictionary<PageViewModelBase, Control> _pages = [];
    private ShellViewModel? _shell;

    /// <summary>Creates.</summary>
    public MainWindow()
    {
        InitializeComponent();

        // 0.1.80 (B3a): back from minimized or hidden, what the app bar marked stale meanwhile (the month's spending) is read.
        Activated += (_, _) => (DataContext as ShellViewModel)?.WindowShown();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_shell is not null)
        {
            _shell.PropertyChanged -= OnShellChanged;
        }

        _shell = DataContext as ShellViewModel;
        if (_shell is not null)
        {
            _shell.PropertyChanged += OnShellChanged;
        }

        Show(_shell?.Current);
    }

    /// <inheritdoc />
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnSizeChanged(e);
        Classes.Set("narrow", e.NewSize.Width < NarrowWidth);
    }

    private void OnShellChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShellViewModel.Current))
        {
            Show(_shell?.Current);
        }
    }

    // The page's view (made by the app's view locator through its own content host) is added once; the others are hidden.
    private void Show(PageViewModelBase? page)
    {
        if (page is not null && !_pages.ContainsKey(page))
        {
            var host = new ContentControl { Content = page };
            _pages[page] = host;
            Pages.Children.Add(host);
        }

        foreach (var (shown, host) in _pages)
        {
            host.IsVisible = ReferenceEquals(shown, page);
        }
    }
}
