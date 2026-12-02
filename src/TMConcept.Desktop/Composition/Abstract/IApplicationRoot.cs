namespace TMConcept.Desktop.Composition;

/// <summary>
/// The Avalonia application of the desktop app (<see cref="App"/>; code layout 4, 0.1.87): it loads its styles, then hands the start to the
/// boot once the framework is ready (the splash first, the services after it).
/// </summary>
public interface IApplicationRoot
{
    /// <summary>Loads the application's XAML (styles and resources).</summary>
    void Initialize();

    /// <summary>The framework is ready: the prepared start begins (nothing in headless tests).</summary>
    void OnFrameworkInitializationCompleted();
}
