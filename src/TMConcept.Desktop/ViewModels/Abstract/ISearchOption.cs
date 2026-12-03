namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// An entry of a searchable drop-down list (music 3, <see cref="ISearchablePicker"/>): its name and its line under the name, both
/// searched.
/// </summary>
public interface ISearchOption
{
    /// <summary>Its name.</summary>
    string Label { get; }

    /// <summary>Its line under the name (empty = none).</summary>
    string Detail { get; }
}
