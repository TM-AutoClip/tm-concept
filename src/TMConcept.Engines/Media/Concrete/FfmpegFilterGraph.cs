using System.Globalization;

namespace TMConcept.Engines.Media;

/// <summary>
/// The mux's ffmpeg inputs and <c>-filter_complex</c> graph, built by the <see cref="IMuxFilterPart"/>s (S4, B12). It numbers the inputs (the
/// silent video is 0), keeps the picture as one chain (a filter is added to it; an overlay ends the chain so far under a label and goes on
/// from there with the laid-over input), and mixes the sounds at the end. The text is the same as the one hand-built method wrote before
/// (MuxTests, StyleMuxTests, MusicMuxTests compare it).
/// </summary>
public sealed class FfmpegFilterGraph : IFfmpegFilterGraph
{
    private readonly List<string> _inputs = [];
    private readonly List<string> _sides = [];
    private readonly List<string> _closed = [];
    private readonly List<string> _filters = [];
    private readonly List<FfmpegAudioStream> _audio = [];
    private string _head = "[0:v]";
    private int _count;

    /// <summary>A graph over <paramref name="silentVideo"/> (input 0).</summary>
    public FfmpegFilterGraph(string silentVideo) => AddInput([], silentVideo);

    /// <summary>The input arguments in order (<c>-i</c> with each input's own options before it).</summary>
    public IReadOnlyList<string> Inputs => _inputs;

    /// <summary>Something is drawn over the picture: it is encoded again (otherwise it is copied).</summary>
    public bool Drawn => _filters.Count > 0 || _closed.Count > 0;

    /// <summary>There is a sound: the output gets the <c>[a]</c> stream.</summary>
    public bool HasAudio => _audio.Count > 0;

    /// <summary>Adds an input (its <paramref name="options"/>, then <c>-i</c> <paramref name="file"/>) and returns its number.</summary>
    public int AddInput(IReadOnlyList<string> options, string file)
    {
        ArgumentNullException.ThrowIfNull(options);
        _inputs.AddRange(options);
        _inputs.AddRange(["-i", file]);
        return _count++;
    }

    /// <summary>Adds a filter to the picture's chain (after everything added before it).</summary>
    public void AddVideoFilter(string filter) => _filters.Add(filter);

    /// <summary>
    /// Lays another input over the picture: <paramref name="side"/> is that input's own chain (written before the picture's chain, labelled
    /// <paramref name="label"/>), <paramref name="overlay"/> the overlay filter. The picture's filters so far are applied first (their chain
    /// ends under a label of its own), later filters apply to the result.
    /// </summary>
    public void AddOverlay(string side, string label, string overlay)
    {
        _sides.Add(side + "[" + label + "]");
        if (_filters.Count > 0)
        {
            var below = "base" + (_closed.Count == 0 ? string.Empty : _closed.Count.ToString(CultureInfo.InvariantCulture));
            _closed.Add(_head + string.Join(',', _filters) + "[" + below + "]");
            _head = "[" + below + "]";
            _filters.Clear();
        }

        _head += "[" + label + "]";
        _filters.Add(overlay);
    }

    /// <summary>Adds a sound (mixed with the others at the end, in the order they were added).</summary>
    public void AddAudio(FfmpegAudioStream stream) => _audio.Add(stream);

    /// <summary>The <c>-filter_complex</c> text, or <c>null</c> when there is nothing to filter (the video is only copied).</summary>
    public string? Filter()
    {
        var chains = new List<string>(_sides);
        chains.AddRange(_closed);
        if (_filters.Count > 0)
        {
            chains.Add(_head + string.Join(',', _filters) + "[v]");
        }

        if (_audio.Count > 1 || _audio.Exists(a => a.AlwaysMixed))
        {
            chains.AddRange(_audio.Select(a => a.Chain + "[" + a.Label + "]"));

            // No normalising: the narration keeps its level, the music its envelope.
            chains.Add(string.Concat(_audio.Select(a => "[" + a.Label + "]"))
                + string.Create(CultureInfo.InvariantCulture, $"amix=inputs={_audio.Count}:normalize=0:dropout_transition=0[a]"));
        }
        else if (_audio.Count == 1)
        {
            chains.Add(_audio[0].Chain + "[a]");
        }

        return chains.Count == 0 ? null : string.Join(';', chains);
    }
}
