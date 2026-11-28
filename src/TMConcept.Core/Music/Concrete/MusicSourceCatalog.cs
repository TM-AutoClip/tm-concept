using TMConcept.Core.Styles;

namespace TMConcept.Core.Music;

/// <inheritdoc cref="IMusicSourceCatalog" />
public sealed class MusicSourceCatalog(IEnumerable<IMusicSourceHandler> handlers) : IMusicSourceCatalog
{
    /// <inheritdoc />
    public IReadOnlyList<IMusicSourceHandler> All { get; } = handlers.OrderBy(h => h.Order).ToList();

    /// <inheritdoc />
    public IMusicSourceHandler? Find(MusicSource source) => All.FirstOrDefault(h => h.Source == source);

    /// <inheritdoc />
    public bool Plays(IMusicSettings? settings) => settings?.Music is { } music && (Find(music.Source)?.Plays ?? true);
}
