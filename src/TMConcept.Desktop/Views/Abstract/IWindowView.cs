namespace TMConcept.Desktop.Views;

/// <summary>A window of the app (code layout 4, 0.1.87): a view that has a title and can be closed (<see cref="WindowBase"/>).</summary>
public interface IWindowView : IView
{
    /// <summary>The window's title.</summary>
    string? Title { get; set; }

    /// <summary>Closes the window.</summary>
    void Close();
}
