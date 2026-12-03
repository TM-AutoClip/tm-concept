namespace TMConcept.Desktop.ViewModels;

/// <summary>A sound cleaner in a Müziklerim row's list (music 5): the cleaner and its name on screen ("… (kurulu değil)" when it is not installed).</summary>
/// <param name="Cleaner">The cleaner.</param>
/// <param name="Name">Its name on screen.</param>
public sealed record MusicCleanerOption(Core.Music.IMusicCleaner Cleaner, string Name) : IMusicCleanerOption
{
    /// <inheritdoc />
    public override string ToString() => Name;
}
