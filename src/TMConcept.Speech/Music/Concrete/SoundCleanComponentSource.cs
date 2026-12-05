using TMConcept.Core.Components;
using TMConcept.Speech.Components;
using TMConcept.Speech.Python;

namespace TMConcept.Speech.Music;

/// <summary>
/// The optional component of "Sesi temizle" (music 5, 3 Dec 2026): noisereduce's Python environment on the processor
/// (<see cref="LocalMusicEnvironments.SoundClean"/>, after the app's Python). Never installed on its own: only when the user cleans a piece
/// with noisereduce and agrees to the one confirmation that lists its download.
/// </summary>
public sealed class SoundCleanComponentSource(IPythonInstaller installer, IPythonLayout layout) : IComponentSource
{
    /// <inheritdoc />
    public IReadOnlyList<IComponent> Components { get; } = [new PythonEnvironmentComponent(LocalMusicEnvironments.SoundClean, installer, layout)];
}
