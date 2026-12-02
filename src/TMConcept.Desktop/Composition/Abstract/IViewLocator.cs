using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace TMConcept.Desktop.Composition;

/// <summary>What <see cref="ViewLocator"/> does for the rest of the app (code layout 4, 0.1.87: every class of the desktop app is bound to an interface of ours; its users take this contract).</summary>
public interface IViewLocator : IDataTemplate
{
    /// <summary>
    /// Adds a mapping. <paramref name="cache"/>: one view per view model, kept and used again (only for view models that live as long as
    /// the app, such as pages and settings sections; never for list items).
    /// </summary>
    IViewLocator Register<TViewModel, TView>(bool cache = false) where TView : Control, new();
}
