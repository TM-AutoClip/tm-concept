namespace TMConcept.Core.Music;

/// <summary>
/// The beat grid of a track (F7, 0.1.45; ReelMimic's <c>beat_grid.py</c>, MIT, written again in C#, no Python): the onset envelope
/// (<c>SpectrumFlux</c>), the tempo between <see cref="MusicLibraryRules.MinBpm"/> and <see cref="MusicLibraryRules.MaxBpm"/> where
/// the envelope's autocorrelation (between two lags, interpolated) is highest, then the phase whose comb of beats collects the most onset
/// energy. The envelope's step <c>i</c> compares frame <c>i + 1</c> with frame <c>i</c>; a sound has risen most when it reaches the middle of
/// that frame's window, so a step is placed there (<c>beat_grid.py</c> prints the frame's start, about 50 ms early; measured on click tracks). Pure.
/// </summary>
public static class BeatTracker
{
    // 0.1.88: was the static class SpectrumFlux, used only here. The onset envelope of a track (F7, 0.1.45; the method of ReelMimic's
    // <c>beat_grid.py</c>, MIT, written again in C#): frames of <see cref="MusicLibraryRules.FluxWindow"/> samples every <see
    // cref="MusicLibraryRules.FluxHop"/> samples under a Hann window, the log magnitude of each frame's spectrum (<c>log(1 + |X|)</c>), the rise from
    // one frame to the next summed over the bins (spectral flux), then the local mean of <see cref="MusicLibraryRules.FluxMean"/> frames taken off
    // and what is left below zero cut. Pure: samples in, numbers out.
    /// <summary>The onset strength of every frame step (frame <c>i + 1</c> against frame <c>i</c>); empty when the samples are shorter than a frame.</summary>
    private static double[] Envelope(ReadOnlySpan<float> samples)
    {
        const int window = MusicLibraryRules.FluxWindow;
        const int hop = MusicLibraryRules.FluxHop;
        if (samples.Length < window)
        {
            return [];
        }

        var frames = ((samples.Length - window) / hop) + 1;
        var hann = new double[window];
        for (var i = 0; i < window; i++)
        {
            hann[i] = 0.5 - (0.5 * Math.Cos(2 * Math.PI * i / (window - 1)));
        }

        var (cos, sin) = Twiddles(window);
        var bins = (window / 2) + 1;
        var previous = new double[bins];
        var current = new double[bins];
        var re = new double[window];
        var im = new double[window];
        var flux = new double[frames - 1];
        for (var f = 0; f < frames; f++)
        {
            var start = f * hop;
            for (var i = 0; i < window; i++)
            {
                re[i] = samples[start + i] * hann[i];
                im[i] = 0;
            }

            Transform(re, im, cos, sin);
            for (var k = 0; k < bins; k++)
            {
                current[k] = Math.Log(1 + Math.Sqrt((re[k] * re[k]) + (im[k] * im[k])));
            }

            if (f > 0)
            {
                var sum = 0.0;
                for (var k = 0; k < bins; k++)
                {
                    var rise = current[k] - previous[k];
                    if (rise > 0)
                    {
                        sum += rise;
                    }
                }

                flux[f - 1] = sum;
            }

            (previous, current) = (current, previous);
        }

        return LessLocalMean(flux);
    }

    /// <summary>
    /// <paramref name="flux"/> less its centred moving mean of <see cref="MusicLibraryRules.FluxMean"/> frames (zero outside the envelope, as
    /// numpy's <c>convolve(..., 'same')</c>), negative values cut to zero.
    /// </summary>
    private static double[] LessLocalMean(IReadOnlyList<double> flux)
    {
        ArgumentNullException.ThrowIfNull(flux);
        const int width = MusicLibraryRules.FluxMean;
        var n = flux.Count;
        var prefix = new double[n + 1];
        for (var i = 0; i < n; i++)
        {
            prefix[i + 1] = prefix[i] + flux[i];
        }

        // numpy's 'same' of an even kernel of 64: the value at i is the mean of flux[i - 32 .. i + 31].
        var before = width / 2;
        var result = new double[n];
        for (var i = 0; i < n; i++)
        {
            var from = Math.Max(0, i - before);
            var to = Math.Min(n, i - before + width);
            var mean = (prefix[to] - prefix[from]) / width;
            result[i] = Math.Max(0, flux[i] - mean);
        }

        return result;
    }

    private static (double[] Cos, double[] Sin) Twiddles(int n)
    {
        var cos = new double[n / 2];
        var sin = new double[n / 2];
        for (var i = 0; i < n / 2; i++)
        {
            cos[i] = Math.Cos(-2 * Math.PI * i / n);
            sin[i] = Math.Sin(-2 * Math.PI * i / n);
        }

        return (cos, sin);
    }

    /// <summary>An in-place radix-2 FFT (the length is a power of two).</summary>
    private static void Transform(double[] re, double[] im, double[] cos, double[] sin)
    {
        var n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            var bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1)
            {
                j ^= bit;
            }

            j ^= bit;
            if (i < j)
            {
                (re[i], re[j]) = (re[j], re[i]);
                (im[i], im[j]) = (im[j], im[i]);
            }
        }

        for (var size = 2; size <= n; size <<= 1)
        {
            var half = size >> 1;
            var step = n / size;
            for (var start = 0; start < n; start += size)
            {
                for (var k = 0; k < half; k++)
                {
                    var wr = cos[k * step];
                    var wi = sin[k * step];
                    var a = start + k;
                    var b = a + half;
                    var tr = (re[b] * wr) - (im[b] * wi);
                    var ti = (re[b] * wi) + (im[b] * wr);
                    re[b] = re[a] - tr;
                    im[b] = im[a] - ti;
                    re[a] += tr;
                    im[a] += ti;
                }
            }
        }
    }

    /// <summary>The grid of mono <paramref name="samples"/> at <paramref name="sampleRate"/>; <c>null</c> when they are too short or silent.</summary>
    public static BeatGrid? Analyze(ReadOnlySpan<float> samples, int sampleRate)
    {
        if (sampleRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate));
        }

        var flux = Envelope(samples);
        return Grid(flux, sampleRate);
    }

    /// <summary>The grid of an onset envelope (<see cref="Envelope"/>) measured at <paramref name="sampleRate"/>; <c>null</c> without onsets.</summary>
    public static BeatGrid? Grid(IReadOnlyList<double> flux, int sampleRate)
    {
        ArgumentNullException.ThrowIfNull(flux);
        var fps = sampleRate / (double)MusicLibraryRules.FluxHop;
        var longest = (int)Math.Ceiling(fps * 60 / MusicLibraryRules.MinBpm) + 2;
        if (flux.Count <= longest * 2 || flux.All(v => v <= 0))
        {
            return null;
        }

        // Only the lags of the searched tempos are needed (not the whole autocorrelation).
        var ac = new double[longest + 1];
        for (var lag = 0; lag <= longest; lag++)
        {
            var sum = 0.0;
            for (var t = 0; t + lag < flux.Count; t++)
            {
                sum += flux[t] * flux[t + lag];
            }

            ac[lag] = sum;
        }

        var bpm = MusicLibraryRules.MinBpm;
        var best = double.MinValue;
        var steps = (int)Math.Round((MusicLibraryRules.MaxBpm - MusicLibraryRules.MinBpm) / MusicLibraryRules.BpmStep);
        for (var s = 0; s < steps; s++)
        {
            var candidate = MusicLibraryRules.MinBpm + (s * MusicLibraryRules.BpmStep);
            var lag = fps * 60 / candidate;
            var whole = (int)lag;
            var part = lag - whole;
            var score = (ac[whole] * (1 - part)) + (ac[whole + 1] * part);
            if (score > best)
            {
                best = score;
                bpm = candidate;
            }
        }

        // The autocorrelation's peak is a whole lag (one lag is 5.8 ms, so 165 bpm reads as 164.1): the tempo is refined around it by the comb
        // itself (an addition to beat_grid.py), so the grid does not drift away from the beats over a long track.
        var (phase, refined) = (0.0, bpm);
        var collected = double.MinValue;
        var low = bpm * (1 - MusicLibraryRules.RefineShare);
        var count = (int)Math.Round(bpm * 2 * MusicLibraryRules.RefineShare / MusicLibraryRules.RefineStep);
        for (var s = 0; s <= count; s++)
        {
            var candidate = low + (s * MusicLibraryRules.RefineStep);
            var (at, score) = Comb(flux, fps, 60 / candidate);
            if (score > collected + 1e-12)
            {
                (collected, phase, refined) = (score, at, candidate);
            }
        }

        var beat = 60 / refined;
        // Step i compares frame i + 1 with frame i: a sound has risen most once it reaches the middle of frame i + 1's Hann window.
        var lead = MusicLibraryRules.OnsetLeadSamples / (double)sampleRate;
        var first = (phase + lead) % beat;
        return new BeatGrid(Math.Round(refined, 2), Math.Round(first, 4));
    }

    /// <summary>
    /// The phase whose comb of beats every <paramref name="beat"/> seconds collects the most onset energy (the envelope read between frames),
    /// and that energy. A sound's rise spreads over the frames its window takes to reach it, so the sums are smoothed over a few phases around
    /// the circle and the middle of the spread wins.
    /// </summary>
    private static (double Phase, double Score) Comb(IReadOnlyList<double> flux, double fps, double beat)
    {
        var length = flux.Count / fps;
        var phases = (int)Math.Ceiling(beat / MusicLibraryRules.PhaseStep);
        var sums = new double[phases];
        for (var j = 0; j < phases; j++)
        {
            var sum = 0.0;
            for (var t = j * MusicLibraryRules.PhaseStep; t < length; t += beat)
            {
                var x = t * fps;
                var index = (int)x;
                if (index + 1 < flux.Count)
                {
                    var part = x - index;
                    sum += (flux[index] * (1 - part)) + (flux[index + 1] * part);
                }
            }

            sums[j] = sum;
        }

        var phase = 0.0;
        var best = double.MinValue;
        var half = Math.Max(1, (int)Math.Round(MusicLibraryRules.PhaseSmoothSeconds / MusicLibraryRules.PhaseStep));
        for (var j = 0; j < phases; j++)
        {
            var sum = 0.0;
            for (var k = -half; k <= half; k++)
            {
                sum += sums[(((j + k) % phases) + phases) % phases];
            }

            if (sum > best + 1e-12)
            {
                best = sum;
                phase = j * MusicLibraryRules.PhaseStep;
            }
        }

        return (phase, best);
    }
}
