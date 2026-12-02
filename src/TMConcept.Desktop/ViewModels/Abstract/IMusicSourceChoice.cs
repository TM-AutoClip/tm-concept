using TMConcept.Core.Music;

namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="MusicSourceChoice"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IMusicSourceChoice
{
    /// <summary>See <see cref="MusicSourceChoice.Handler"/>.</summary>
    IMusicSourceHandler Handler { get; }

    /// <summary>See <see cref="MusicSourceChoice.Label"/>.</summary>
    string Label { get; }

    /// <summary>See <see cref="MusicSourceChoice.Enabled"/>.</summary>
    bool Enabled { get; }

    /// <summary>See <see cref="MusicSourceChoice.Value"/>.</summary>
    int Value { get; }
}
