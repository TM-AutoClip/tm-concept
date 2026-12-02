using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="ModelOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IModelOption
{
    /// <summary>See <see cref="ModelOption.Model"/>.</summary>
    CatalogModel? Model { get; }

    /// <summary>See <see cref="ModelOption.Label"/>.</summary>
    string Label { get; }
}
