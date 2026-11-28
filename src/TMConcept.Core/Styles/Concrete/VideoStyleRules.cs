using System.Text.Json;
using TMConcept.Core.Render;

namespace TMConcept.Core.Styles;

/// <summary>
/// Pure helpers of templates (S1, 28 Nov 2026: only lookups and calculations without a decision stay static, <c>memory/kod</c> rule): the
/// palette and font catalogues, the text weights of an emphasis, the closing tables, a template's copy and content comparison, the music's
/// mix factors. What a video's settings resolve to is <see cref="IStyleResolver"/>; what can be saved is the
/// <see cref="IChoiceCheck{T}"/> list (<see cref="IChoiceProblems{T}"/>).
/// </summary>
public static class VideoStyleRules
{
    /// <summary>A palette by id; <c>null</c> when unknown.</summary>
    public static VideoPalette? FindPalette(string? id) => VideoPalettes.All.FirstOrDefault(p => p.Id == id);

    /// <summary>A font by id (a shipped one, or one installed on this computer); <c>null</c> when unknown or not installed here.</summary>
    public static VideoFont? FindFont(string? id) => VideoFonts.All.FirstOrDefault(f => f.Id == id) ?? SystemFonts.Find(id);

    /// <summary>The weight of on-screen text (CSS: 400 or 700; <see cref="FontEmphasis.Auto"/> is regular).</summary>
    public static int TextWeight(IIdentitySettings style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return style.FontEmphasis is FontEmphasis.Bold or FontEmphasis.BoldItalic ? 700 : 400;
    }

    /// <summary>The weight of titles (<see cref="FontEmphasis.Auto"/> keeps them bold, any other choice is used as it is).</summary>
    public static int TitleWeight(IIdentitySettings style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return style.FontEmphasis == FontEmphasis.Auto ? 700 : TextWeight(style);
    }

    /// <summary>The text is italic.</summary>
    public static bool Italic(IIdentitySettings style)
    {
        ArgumentNullException.ThrowIfNull(style);
        return style.FontEmphasis is FontEmphasis.Italic or FontEmphasis.BoldItalic;
    }

    /// <summary>
    /// The subtitles are bold: <see cref="FontEmphasis.Auto"/> when the font has a bold weight (the look before), else the chosen weight.
    /// </summary>
    public static bool SubtitlesBold(IIdentitySettings style, VideoFont font)
    {
        ArgumentNullException.ThrowIfNull(style);
        ArgumentNullException.ThrowIfNull(font);
        return style.FontEmphasis == FontEmphasis.Auto ? font.BoldFile is not null : TextWeight(style) == 700;
    }

    /// <summary>The verb a platform uses: YouTube subscribe, Instagram and TikTok follow.</summary>
    public static ClosingWording Wording(ClosingPlatform platform) =>
        platform == ClosingPlatform.YouTube ? ClosingWording.Subscribe : ClosingWording.Follow;

    /// <summary>The closing sentences of a language; <c>null</c> when <see cref="ClosingPhrases"/> has none.</summary>
    public static ClosingLanguage? ClosingFor(string language) => ClosingPhrases.All.FirstOrDefault(l => l.Code == language);

    /// <summary>The same template content (every field but the change time), for "unsaved changes" in Settings.</summary>
    public static bool SameContent(VideoStyle a, VideoStyle b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        var left = Copy(a);
        var right = Copy(b);
        left.UpdatedAtUtc = right.UpdatedAtUtc;
        left.Name = left.Name.Trim();
        right.Name = right.Name.Trim();
        return JsonSerializer.Serialize(left, CoreJsonContext.Default.VideoStyle) == JsonSerializer.Serialize(right, CoreJsonContext.Default.VideoStyle);
    }

    /// <summary>
    /// The old three-colour theme of the input file, filled from the palette, so code that reads <c>theme</c> (kept code made before
    /// templates) follows the template too.
    /// </summary>
    public static RenderTheme Theme(VideoPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return new RenderTheme { Background = palette.Background, Accent = palette.Accent, Text = palette.Text };
    }

    /// <summary>A deep copy (through the source-generated JSON, so a field added later is copied too).</summary>
    public static VideoStyle Copy(VideoStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);
        var json = JsonSerializer.Serialize(style, CoreJsonContext.Default.VideoStyle);
        return JsonSerializer.Deserialize(json, CoreJsonContext.Default.VideoStyle)
            ?? throw new InvalidOperationException("The template could not be copied.");
    }

    /// <summary>
    /// The music's levels as factors and its fade-out, kept inside the editor's bounds (<see cref="MusicMixDefaults"/>): the level where
    /// nobody speaks, the level under narration (the level lowered by the ducking) and the fade-out in seconds.
    /// </summary>
    public static (double Level, double Ducked, double FadeOutSeconds) MusicMix(VideoMusic music)
    {
        ArgumentNullException.ThrowIfNull(music);
        var level = Math.Clamp(Finite(music.LevelDb, MusicMixDefaults.LevelDb), MusicMixDefaults.MinLevelDb, MusicMixDefaults.MaxLevelDb);
        var duck = Math.Clamp(Finite(music.DuckDb, MusicMixDefaults.DuckDb), MusicMixDefaults.MinDuckDb, 0);
        var fade = Math.Clamp(Finite(music.FadeOutSeconds, MusicMixDefaults.FadeOutSeconds), 0, MusicMixDefaults.MaxFadeOutSeconds);
        return (Media.MusicEnvelope.Linear(level), Media.MusicEnvelope.Linear(level + duck), fade);
    }

    private static double Finite(double value, double fallback) => double.IsFinite(value) ? value : fallback;
}
