using System.ComponentModel;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// What every view model of the app is (code layout 4, 0.1.87: the developer's rule of 1 Dec 2026, every class bound to an interface of ours):
/// an object a view binds to, which tells the view when a property changed. Pages, settings sections, dialogs and list rows all derive from
/// <see cref="ViewModelBase"/>, so a shared behaviour of view models has one place.
/// </summary>
public interface IViewModel : INotifyPropertyChanged
{
}
