namespace TMConcept.Desktop.ViewModels;

/// <summary>The read side of <see cref="MusicCleanerOption"/> (code layout 4: every record of the desktop app is bound to a contract of its own).</summary>
public interface IMusicCleanerOption
{
    /// <summary>See <see cref="MusicCleanerOption.Cleaner"/>.</summary>
    Core.Music.IMusicCleaner Cleaner { get; }

    /// <summary>See <see cref="MusicCleanerOption.Name"/>.</summary>
    string Name { get; }
}
