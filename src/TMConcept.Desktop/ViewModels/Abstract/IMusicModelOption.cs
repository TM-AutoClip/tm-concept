using TMConcept.Core.Models;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="MusicModelOption"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IMusicModelOption
{
    /// <summary>See <see cref="MusicModelOption.Key"/>.</summary>
    string Key { get; }

    /// <summary>See <see cref="MusicModelOption.Label"/>.</summary>
    string Label { get; }

    /// <summary>See <see cref="MusicModelOption.Model"/>.</summary>
    CatalogModel Model { get; }

    /// <summary>See <see cref="MusicModelOption.Ready"/>.</summary>
    bool Ready { get; }

    /// <summary>See <see cref="MusicModelOption.Group"/>.</summary>
    ModelListGroup Group { get; }

    /// <summary>See <see cref="MusicModelOption.IsCaution"/>.</summary>
    bool IsCaution { get; }

    /// <summary>See <see cref="MusicModelOption.IsTight"/>.</summary>
    bool IsTight { get; }

    /// <summary>See <see cref="MusicModelOption.IsError"/>.</summary>
    bool IsError { get; }

    /// <summary>See <see cref="MusicModelOption.Local"/>.</summary>
    bool Local { get; }
}
