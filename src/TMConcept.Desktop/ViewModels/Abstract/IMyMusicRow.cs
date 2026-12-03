namespace TMConcept.Desktop.ViewModels;

/// <summary>The contract of <see cref="MyMusicRowViewModel"/> (code layout 4: every row of the desktop app is bound to a contract of its own).</summary>
public interface IMyMusicRow
{
    /// <summary>See <see cref="MyMusicRowViewModel.Entry"/>.</summary>
    Core.Music.MyMusicEntry Entry { get; }

    /// <summary>See <see cref="MyMusicRowViewModel.Detail"/>.</summary>
    string Detail { get; }

    /// <summary>See <see cref="MyMusicRowViewModel.Title"/>.</summary>
    string Title { get; }

    /// <summary>See <see cref="MyMusicRowViewModel.Cleaners"/>.</summary>
    IReadOnlyList<IMusicCleanerOption> Cleaners { get; }

    /// <summary>See <see cref="MyMusicRowViewModel.Cleaner"/>.</summary>
    IMusicCleanerOption? Cleaner { get; set; }

    /// <summary>See <see cref="MyMusicRowViewModel.EditTitle"/>.</summary>
    string EditTitle { get; set; }

    /// <summary>See <see cref="MyMusicRowViewModel.HasVideo"/>.</summary>
    bool HasVideo { get; }
}
