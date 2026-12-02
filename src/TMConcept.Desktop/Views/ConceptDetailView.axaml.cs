using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Views;

/// <summary>
/// The concept detail panel. Delete opens a small menu: "I did not like the topic", "I did not like the telling", "Just delete" (the reason
/// goes to the prompts as a dislike); the list rows' Delete is "just delete" at once. The text is one selectable block (0.1.82, B8): a run
/// per line, scene lines bold, built once per change of the lines (a card fills its lines one by one; the block is built after the last).
/// </summary>
public sealed partial class ConceptDetailView : UserControl
{
    private ConceptDetailViewModel? _detail;
    private INotifyCollectionChanged? _lines;
    private bool _queued;

    /// <summary>Creates.</summary>
    public ConceptDetailView() => InitializeComponent();

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_detail is not null)
        {
            _detail.PropertyChanged -= OnDetailChanged;
        }

        _detail = DataContext as ConceptDetailViewModel;
        if (_detail is not null)
        {
            _detail.PropertyChanged += OnDetailChanged;
        }

        Follow();
    }

    private void OnDetailChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ConceptDetailViewModel.Lines) or nameof(ConceptDetailViewModel.Card))
        {
            Follow();
        }
    }

    // The shown lines changed (another concept): listen to the new list and build the block.
    private void Follow()
    {
        if (_lines is not null)
        {
            _lines.CollectionChanged -= OnLinesChanged;
        }

        _lines = _detail?.Lines as INotifyCollectionChanged;
        if (_lines is not null)
        {
            _lines.CollectionChanged += OnLinesChanged;
        }

        Rebuild();
    }

    private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    // Once per burst of changes: the lines of a card arrive one by one.
    private void Rebuild()
    {
        if (_queued)
        {
            return;
        }

        _queued = true;
        Dispatcher.UIThread.Post(Build, DispatcherPriority.Background);
    }

    private void Build()
    {
        _queued = false;
        var inlines = new InlineCollection();
        foreach (var line in _detail?.Lines ?? [])
        {
            if (inlines.Count > 0)
            {
                inlines.Add(new LineBreak());
            }

            // A scene line takes the theme's scene look (Run.scene in Theme/Controls.axaml: its colour follows the theme).
            var run = new Run(line.Text);
            run.Classes.Set("scene", line.IsScene);
            inlines.Add(run);
        }

        TextLines.Inlines = inlines;
    }

    /// <summary>
    /// Opens the delete menu. Built here with its commands set directly: a flyout lives in its own popup, where a binding to the panel's
    /// data context would not reach.
    /// </summary>
    private void OnTrashClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || DataContext is not ConceptDetailViewModel detail)
        {
            return;
        }

        var menu = new MenuFlyout { Placement = PlacementMode.TopEdgeAlignedLeft };
        menu.Items.Add(Item("concepts.trash.topic", detail.TrashTopicCommand));
        menu.Items.Add(Item("concepts.trash.telling", detail.TrashTellingCommand));
        menu.Items.Add(Item("concepts.trash.just", detail.TrashJustCommand));
        FlyoutBase.SetAttachedFlyout(button, menu);
        FlyoutBase.ShowAttachedFlyout(button);
        e.Handled = true;
    }

    private MenuItem Item(string key, ICommand command) => new()
    {
        Header = this.TryFindResource(key, out var text) ? text : key,
        Command = command,
    };
}
