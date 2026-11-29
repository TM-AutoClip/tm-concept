using TMConcept.Core.Activity;
using TMConcept.Core.Music;
using TMConcept.Core.References;
using TMConcept.Desktop.Components;
using TMConcept.Desktop.Dialogs;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.Music;

namespace TMConcept.Desktop.ViewModels;

/// <inheritdoc cref="IMusicFormFactory" />
public sealed class MusicFormFactory(IMusicModelList models, IMusicLibrary library, IMusicSearch search, IMusicLibraryInstaller libraryInstaller,
    IReferenceMeasurer measurer, IReferenceTempoMapper references, IFilePicker files, IReferenceToolsInstaller referenceTools, IActivityLog activity, Localizer text) : IMusicFormFactory
{
    /// <inheritdoc />
    public MusicGenerateViewModel Generate() => new(models);

    /// <inheritdoc />
    public MusicPickerViewModel Picker(MusicTrack? track) => new(library, search, libraryInstaller, activity, text, track);

    /// <inheritdoc />
    public ReferenceVideoViewModel Reference(ReferenceTempoProfile? profile) => new(measurer, references, files, referenceTools, activity, text, profile);
}
