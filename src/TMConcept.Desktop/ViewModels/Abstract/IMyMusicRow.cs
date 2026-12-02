namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="MyMusicRow"/> (code layout 4: every record and data class of the desktop app is bound to a contract of its own).</summary>
public interface IMyMusicRow
{
    /// <summary>See <see cref="MyMusicRow.Entry"/>.</summary>
    Core.Music.MyMusicEntry Entry { get; }

    /// <summary>See <see cref="MyMusicRow.Detail"/>.</summary>
    string Detail { get; }

    /// <summary>See <see cref="MyMusicRow.Title"/>.</summary>
    string Title { get; }
}
