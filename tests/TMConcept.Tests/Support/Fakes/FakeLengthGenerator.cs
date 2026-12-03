using TMConcept.Core.Models;
using TMConcept.Core.Music;

namespace TMConcept.Tests.Fakes;

/// <summary>
/// A music generator of the tests (music 1): makes a small file per piece and records the request; each piece is as long as asked unless
/// <see cref="MadeSeconds"/> says otherwise (read back through <see cref="LengthOf"/>); its model has the given abilities and settings.
/// </summary>
internal sealed class FakeLengthGenerator(CatalogModel entry) : AudioGeneratorBase
{
    private readonly Dictionary<string, double> _lengths = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The model's abilities (null = any length at once).</summary>
    public IMusicAbilities? Abilities { get; init; }

    /// <summary>The model's settings (null = none).</summary>
    public Action<FakeMusicModel>? Declare { get; init; }

    /// <summary>How long every made piece really is (null = as asked).</summary>
    public double? MadeSeconds { get; init; }

    /// <summary>The request (counted from 1) that fails with a <see cref="MusicGenerationException"/> (0 = none fails).</summary>
    public int FailAt { get; init; }

    /// <summary>Every request, in order.</summary>
    public List<MusicGenerationRequest> Requests { get; } = [];

    /// <inheritdoc />
    public override AudioKind Kinds => AudioKind.Music;

    /// <summary>The length of a made piece's file (null for another file).</summary>
    public double? LengthOf(string file) => _lengths.TryGetValue(file, out var seconds) ? seconds : null;

    /// <inheritdoc />
    public override bool Ready(CatalogModel model) => Makes(model);

    /// <inheritdoc />
    public override async Task<GeneratedMusic> GenerateAsync(MusicGenerationRequest request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        if (Requests.Count == FailAt)
        {
            throw new MusicGenerationException("fake piece failure") { Code = MusicFailure.Process };
        }

        Directory.CreateDirectory(request.OutputFolder);
        var file = Path.Combine(request.OutputFolder, "piece.wav");
        await File.WriteAllBytesAsync(file, [0x52, 0x49, 0x46, 0x46], cancellationToken);
        _lengths[file] = MadeSeconds ?? request.Seconds;
        return Made(file, entry, request.Seconds);
    }

    /// <inheritdoc />
    protected override bool Makes(CatalogModel model) => ModelBase.KeyOf(model) == ModelBase.KeyOf(entry);

    /// <inheritdoc />
    protected override IMusicModel Describe(CatalogModel model) => new FakeMusicModel(model, Abilities, Declare);
}
