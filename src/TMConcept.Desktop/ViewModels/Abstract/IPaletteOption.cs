using Avalonia.Media;
using TMConcept.Core.Styles;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="PaletteOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IPaletteOption
{
    /// <summary>See <see cref="PaletteOption.Palette"/>.</summary>
    VideoPalette Palette { get; }

    /// <summary>See <see cref="PaletteOption.Label"/>.</summary>
    string Label { get; }

    /// <summary>See <see cref="PaletteOption.Swatches"/>.</summary>
    IReadOnlyList<IBrush> Swatches { get; }

    /// <summary>See <see cref="PaletteOption.SavedId"/>.</summary>
    Guid? SavedId { get; }

    /// <summary>See <see cref="PaletteOption.Own"/>.</summary>
    bool Own { get; }

    /// <summary>See <see cref="PaletteOption.Editable"/>.</summary>
    bool Editable { get; }
}
