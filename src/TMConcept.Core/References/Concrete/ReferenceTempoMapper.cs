using System.Globalization;
using System.Text;
using TMConcept.Core.Speech;
using TMConcept.Core.Styles;

namespace TMConcept.Core.References;

/// <summary>
/// What a measured reference (<see cref="ReferenceTempoProfile"/>) means for a template (S1, 0.1.52). The narration tempo is the nearest of
/// the three by changes every 10 seconds (on a log scale: <see cref="NarrationTempoTargets"/> 4 / 3 / 1.5); the plan's targets are the
/// reference's own numbers (cuts every 10 s between 1 and 6, camera share between 0.1 and 0.9) with the ease of its camera moves in the
/// tempo's family first (out → expo / power2 / sine out, in → … in, in-out → … inOut) and always checked by the plan rule
/// (<see cref="Plans.TempoTargetRule"/>), both too few and too many. The transition energy is the tempo's. The palette suggestion is
/// <see cref="PaletteDesigner.FromBase"/> of its most colourful main colour, light when the reference is bright; it is taken only when the
/// user agrees. A DI service since S6 of the code layout report (B16): the tempos, their targets, ease families and energies are the tempo
/// catalog's (<see cref="ITempoCatalog"/>), no <c>switch</c> on the tempo here.
/// </summary>
public sealed class ReferenceTempoMapper(ITempoCatalog tempos) : IReferenceTempoMapper
{
    /// <summary>Fewest changes every 10 s a reference target asks for.</summary>
    public const double MinChanges = 1;

    /// <summary>Most changes every 10 s a reference target asks for (a plan cannot change more often than its sentences anyway).</summary>
    public const double MaxChanges = 6;

    /// <summary>Lowest camera share a reference target asks for.</summary>
    public const double MinCameraShare = 0.1;

    /// <summary>Highest camera share a reference target asks for.</summary>
    public const double MaxCameraShare = 0.9;

    private const double Colourful = 10;

    /// <inheritdoc />
    public ReferenceSuggestion Suggest(ReferenceTempoProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var tempo = tempos.Nearest(profile.CutsPer10Seconds);
        return new ReferenceSuggestion(tempo.Kind, Target(profile, tempo), tempo.Energy, Palette(profile));
    }

    /// <inheritdoc />
    public NarrationTempo NearestTempo(double cutsPer10Seconds) => tempos.Nearest(cutsPer10Seconds).Kind;

    /// <inheritdoc />
    public TempoTarget Target(ReferenceTempoProfile profile, ITempoProfile tempo)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(tempo);
        var changes = Math.Round(Math.Clamp(profile.CutsPer10Seconds, MinChanges, MaxChanges), 1);
        var camera = Math.Round(Math.Clamp(profile.CameraShare, MinCameraShare, MaxCameraShare), 2);
        var eases = new List<string> { Ease(profile.Ease, tempo) };
        eases.AddRange(tempo.Target.Eases.Where(e => !eases.Contains(e, StringComparer.Ordinal)));
        return new TempoTarget(changes, camera, eases, Checked: true);
    }

    /// <inheritdoc />
    public TempoTarget? Target(ITempoSettings? style) =>
        style?.Reference is { } reference ? Target(reference, tempos.Of(style)) : null;

    /// <inheritdoc />
    public string Ease(EaseShape shape, ITempoProfile tempo)
    {
        ArgumentNullException.ThrowIfNull(tempo);
        return shape switch
        {
            EaseShape.Out => tempo.EaseFamily + ".out",
            EaseShape.In => tempo.InEaseFamily + ".in",
            _ => tempo.InEaseFamily + ".inOut",
        };
    }

    /// <inheritdoc />
    public VideoPalette? Palette(ReferenceTempoProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var colours = profile.Palette.Where(c => PaletteColors.TryParse(c, out _)).ToList();
        if (colours.Count == 0)
        {
            return null;
        }

        var chosen = colours.Select(c => (Hex: c, Chroma: Chroma(c))).OrderByDescending(c => c.Chroma).First();
        var basis = chosen.Chroma >= Colourful ? chosen.Hex : colours[0];
        return PaletteDesigner.FromBase(basis, light: profile.LabL >= 60);
    }

    /// <inheritdoc />
    public IReadOnlyList<(int Scene, double Share)> Moments(ReferenceTempoProfile? profile, IReadOnlyList<double> sceneSeconds)
    {
        ArgumentNullException.ThrowIfNull(sceneSeconds);
        if (profile is null || profile.Peaks.Count == 0 || sceneSeconds.Count == 0)
        {
            return [];
        }

        var total = sceneSeconds.Sum();
        if (total <= 0)
        {
            return [];
        }

        var moments = new List<(int, double)>();
        foreach (var share in profile.Peaks.Where(p => p is >= 0 and <= 1).Order())
        {
            var at = share * total;
            var elapsed = 0.0;
            var scene = sceneSeconds.Count;
            for (var i = 0; i < sceneSeconds.Count; i++)
            {
                elapsed += sceneSeconds[i];
                if (at < elapsed)
                {
                    scene = i + 1;
                    break;
                }
            }

            if (moments.All(m => m.Item1 != scene))
            {
                moments.Add((scene, share));
            }
        }

        return moments;
    }

    /// <inheritdoc />
    public string PlanText(ITempoSettings? style, IReadOnlyList<double> sceneSeconds)
    {
        ArgumentNullException.ThrowIfNull(sceneSeconds);
        if (style?.Reference is not { } reference)
        {
            return string.Empty;
        }

        var c = CultureInfo.InvariantCulture;
        var text = new StringBuilder("Reference video: the user wants the tempo of a reference video");
        if (reference.CameraDirection != CameraDirection.None)
        {
            text.Append(c, $"; its camera mostly moves {reference.CameraDirection.ToString().ToLowerInvariant()}");
        }

        text.Append('.');
        if (Moments(reference, sceneSeconds) is { Count: > 0 } moments)
        {
            text.Append(" Emphasis moments (give these scenes the strongest beat: a camera push, a counter, a highlight): ");
            text.Append(string.Join(", ", moments.Select(m => string.Create(c, $"scene {m.Scene} (at {m.Share * 100:0}% of the video)"))));
            text.Append('.');
        }

        return text.ToString();
    }

    private static double Chroma(string hex)
    {
        if (!PaletteColors.TryParse(hex, out var colour))
        {
            return 0;
        }

        var (_, a, b) = LabColor.FromRgb(colour.R, colour.G, colour.B);
        return Math.Sqrt((a * a) + (b * b));
    }
}
