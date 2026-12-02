using CommunityToolkit.Mvvm.ComponentModel;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The base of every view model (code layout 4, 0.1.87): CommunityToolkit's <see cref="ObservableObject"/> (property change notices, the
/// [ObservableProperty] source generator) bound to <see cref="IViewModel"/>. Before 0.1.87 about forty view models derived from
/// ObservableObject directly and carried no interface of ours.
/// </summary>
public abstract class ViewModelBase : ObservableObject, IViewModel
{
}
