using TMConcept.Core.Music;
using TMConcept.Core.References;

namespace TMConcept.Desktop.ViewModels;

/// <summary>
/// The parts of the music forms (S3, B8: before, each form made its parts with <c>new</c> and a bag of delegates): the music model choice
/// shared by the music page and the video page, the ready library's track and search, the reference video. Each call makes a new part.
/// </summary>
public interface IMusicFormFactory
{
    /// <summary>A new, empty music model choice (<see cref="MusicGenerateViewModel.LoadAsync"/> fills it).</summary>
    MusicGenerateViewModel Generate();

    /// <summary>A new, empty settings panel of the chosen music model (music 1; <see cref="MusicSettingsViewModel.ShowAsync"/> fills it).</summary>
    MusicSettingsViewModel Settings();

    /// <summary>
    /// A new, empty music prompt form (music 2: the prompt, the details, the words, the preview of what is sent;
    /// <see cref="MusicComposerViewModel.Show"/> gives it a model).
    /// </summary>
    MusicComposerViewModel Composer();

    /// <summary>The library music's part showing <paramref name="track"/> (null = chosen by each video's concept).</summary>
    MusicPickerViewModel Picker(MusicTrack? track);

    /// <summary>The reference video's part showing <paramref name="profile"/> (null = none).</summary>
    ReferenceVideoViewModel Reference(ReferenceTempoProfile? profile);
}
