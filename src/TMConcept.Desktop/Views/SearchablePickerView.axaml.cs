using Avalonia.Input;
using Avalonia.Threading;

namespace TMConcept.Desktop.Views;

/// <summary>
/// The searchable drop-down list (music 3): the view of an <see cref="ViewModels.ISearchablePicker"/>, its data context. Opened, the
/// search box takes the keyboard at once (typing filters without a click first); Escape closes the list.
/// </summary>
public sealed partial class SearchablePickerView : ViewBase
{
    /// <summary>Creates.</summary>
    public SearchablePickerView()
    {
        InitializeComponent();
        ListPopup.Opened += (_, _) => Dispatcher.UIThread.Post(() => Query.Focus(NavigationMethod.Tab), DispatcherPriority.Input);
        Query.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape && DataContext is ViewModels.ISearchablePicker picker)
            {
                picker.IsOpen = false;
                e.Handled = true;
            }
        };
    }
}
