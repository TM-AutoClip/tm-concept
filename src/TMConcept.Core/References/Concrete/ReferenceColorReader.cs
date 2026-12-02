namespace TMConcept.Core.References;

/// <summary>
/// The colour of a reference from small RGB frames (<see cref="ReferenceLimits.ColorWidth"/> × <see cref="ReferenceLimits.ColorHeight"/>, three
/// bytes a pixel, as ffmpeg writes them with <c>format=rgb24 -f rawvideo</c>), one frame at a time: the mean CIELAB (ReelMimic <c>look.py</c>
/// measures the colour arc in CIELAB, MIT), the mean brightness (luma) and saturation (HSV), and a sample of pixels whose clusters
/// (<see cref="MainColours"/>) are the main colours. The sample is thinned evenly when it is full, so a long video needs no more memory
/// than a short one. Pure arithmetic.
/// </summary>
/// <remarks>
/// 0.1.88 review: the clustering was the static class <c>PaletteClusters</c>, used only here (its allow-list line called its method
/// <c>Main</c> a program entry point); it is this class's own private part now.
/// </remarks>
public sealed class ReferenceColorReader : IReferenceColorReader
{
    private const int Pixels = ReferenceLimits.ColorWidth * ReferenceLimits.ColorHeight;

    // Two main colours closer than this (ΔE76) are one: the smaller is left out.
    private const double SameColour = 6;

    private readonly List<(double L, double A, double B)> _sample = [];
    private double _l;
    private double _a;
    private double _b;
    private double _brightness;
    private double _saturation;
    private long _count;
    private long _seen;
    private int _stride = 1;

    /// <summary>Bytes of one frame.</summary>
    public const int FrameBytes = Pixels * 3;

    /// <summary>Frames read.</summary>
    public int Frames { get; private set; }

    /// <summary>Adds the next frame (exactly <see cref="FrameBytes"/> bytes).</summary>
    public void Add(ReadOnlySpan<byte> frame)
    {
        if (frame.Length != FrameBytes)
        {
            throw new ArgumentException("A colour frame of the reference measure has " + FrameBytes + " bytes.", nameof(frame));
        }

        for (var i = 0; i < FrameBytes; i += 3)
        {
            var (r, g, b) = (frame[i], frame[i + 1], frame[i + 2]);
            var lab = LabColor.FromRgb(r, g, b);
            _l += lab.L;
            _a += lab.A;
            _b += lab.B;
            _brightness += ((0.2126 * r) + (0.7152 * g) + (0.0722 * b)) / 255;
            var max = Math.Max(r, Math.Max(g, b));
            var min = Math.Min(r, Math.Min(g, b));
            _saturation += max == 0 ? 0 : (max - min) / (double)max;
            _count++;
            if (_seen++ % _stride == 0)
            {
                _sample.Add(lab);
                if (_sample.Count >= ReferenceLimits.PaletteSamples)
                {
                    // Full: keep every second sample and take every second pixel from now on.
                    for (var k = 0; k < _sample.Count / 2; k++)
                    {
                        _sample[k] = _sample[2 * k];
                    }

                    _sample.RemoveRange(_sample.Count / 2, _sample.Count - (_sample.Count / 2));
                    _stride *= 2;
                }
            }
        }

        Frames++;
    }

    /// <summary>Every frame of <paramref name="stream"/> (a last part shorter than a frame is left out).</summary>
    public async Task AddAllAsync(Stream stream, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var buffer = new byte[FrameBytes];
        while (true)
        {
            var read = await stream.ReadAtLeastAsync(buffer, FrameBytes, throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false);
            if (read < FrameBytes)
            {
                return;
            }

            Add(buffer);
        }
    }

    /// <summary>The colour read so far; null before the first frame.</summary>
    public ReferenceColors? Result()
    {
        if (_count == 0)
        {
            return null;
        }

        return new ReferenceColors(_l / _count, _a / _count, _b / _count, _brightness / _count, _saturation / _count,
            MainColours(_sample, ReferenceLimits.PaletteSize));
    }

    /// <summary>
    /// At most <paramref name="count"/> main colours of <paramref name="samples"/> (none for no samples): k-means in CIELAB (distance = ΔE76),
    /// started from the samples at evenly spaced lightness quantiles so the result is the same on every run,
    /// <see cref="ReferenceLimits.PaletteRounds"/> rounds; the clusters by size, most of the picture first, each as #RRGGBB. Empty clusters and
    /// one that is nearly the same colour as a bigger one (ΔE below 6) are left out.
    /// </summary>
    private static IReadOnlyList<string> MainColours(IReadOnlyList<(double L, double A, double B)> samples, int count)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (samples.Count == 0 || count <= 0)
        {
            return [];
        }

        var k = Math.Min(count, samples.Count);
        var sorted = samples.OrderBy(s => s.L).ThenBy(s => s.A).ThenBy(s => s.B).ToList();
        var centres = Enumerable.Range(0, k).Select(i => sorted[(int)((i + 0.5) * sorted.Count / k)]).ToArray();
        var owner = new int[samples.Count];
        for (var round = 0; round < ReferenceLimits.PaletteRounds; round++)
        {
            var changed = false;
            for (var i = 0; i < samples.Count; i++)
            {
                var best = Nearest(centres, samples[i]);
                changed |= best != owner[i];
                owner[i] = best;
            }

            var sums = new (double L, double A, double B, int N)[k];
            for (var i = 0; i < samples.Count; i++)
            {
                var s = samples[i];
                var o = owner[i];
                sums[o] = (sums[o].L + s.L, sums[o].A + s.A, sums[o].B + s.B, sums[o].N + 1);
            }

            for (var c = 0; c < k; c++)
            {
                if (sums[c].N > 0)
                {
                    centres[c] = (sums[c].L / sums[c].N, sums[c].A / sums[c].N, sums[c].B / sums[c].N);
                }
            }

            if (!changed && round > 0)
            {
                break;
            }
        }

        var sizes = new int[k];
        foreach (var o in owner)
        {
            sizes[o]++;
        }

        var kept = new List<(double L, double A, double B)>();
        foreach (var c in Enumerable.Range(0, k).Where(c => sizes[c] > 0).OrderByDescending(c => sizes[c]).ThenBy(c => c))
        {
            if (kept.All(o => Distance(o, centres[c]) >= SameColour))
            {
                kept.Add(centres[c]);
            }
        }

        return [.. kept.Select(c => LabColor.ToHex(c.L, c.A, c.B))];
    }

    private static int Nearest((double L, double A, double B)[] centres, (double L, double A, double B) sample)
    {
        var best = 0;
        var distance = double.MaxValue;
        for (var c = 0; c < centres.Length; c++)
        {
            var d = Distance(centres[c], sample);
            if (d < distance)
            {
                distance = d;
                best = c;
            }
        }

        return best;
    }

    private static double Distance((double L, double A, double B) first, (double L, double A, double B) second)
    {
        var (dl, da, db) = (first.L - second.L, first.A - second.A, first.B - second.B);
        return Math.Sqrt((dl * dl) + (da * da) + (db * db));
    }
}

