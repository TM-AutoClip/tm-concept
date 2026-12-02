using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace TMConcept.Core.Render;

/// <summary>Builds and serializes the render input.</summary>
public static class RenderInputBuilder
{
    /// <summary>The input's file name in an engine project (the engines' skeletons read it under this name).</summary>
    public const string FileName = "input.json";

    /// <summary>Indented JSON for the work folder (Turkish letters unescaped).</summary>
    public static JsonSerializerOptions FileJson { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        TypeInfoResolver = CoreJsonContext.Default,
    };

    private static readonly JsonSerializerOptions HtmlJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        Encoder = JavaScriptEncoder.Default,
        TypeInfoResolver = CoreJsonContext.Default,
    };

    /// <summary>
    /// Builds the input from scene lengths: frames = ceil(ms × fps / 1000), scenes one after another, at least
    /// <see cref="RenderTiming.SceneMinMs"/> each, <see cref="RenderTiming.ClosingMs"/> and <paramref name="endHoldMs"/> (the closing card's
    /// silent hold, <see cref="Styles.IStyleResolver.EndHoldMs"/>) added to the last scene.
    /// </summary>
    public static RenderInput Build(string title, string language, IReadOnlyList<RenderSceneSource> scenes, int width, int height, int fps,
        RenderTheme? theme = null, long endHoldMs = 0)
    {
        ArgumentNullException.ThrowIfNull(scenes);
        if (scenes.Count == 0)
        {
            throw new ArgumentException("At least one scene is needed.", nameof(scenes));
        }

        if (fps <= 0 || width <= 0 || height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(fps), "Size and fps must be positive.");
        }

        var input = new RenderInput { Width = width, Height = height, Fps = fps, Language = language, Title = title, Theme = theme ?? new RenderTheme() };
        var frame = 0;
        for (var i = 0; i < scenes.Count; i++)
        {
            var source = scenes[i];
            var ms = Math.Max(RenderTiming.SceneMinMs, source.AudioMs) + (i == scenes.Count - 1 ? RenderTiming.ClosingMs + Math.Max(0, endHoldMs) : 0);
            var count = (int)Math.Ceiling(ms * fps / 1000.0);
            input.Scenes.Add(new RenderScene
            {
                Number = i + 1,
                StartFrame = frame,
                FrameCount = count,
                StartSeconds = Math.Round(frame / (double)fps, 3),
                DurationSeconds = Math.Round(count / (double)fps, 3),
                Visual = source.Visual,
                Caption = source.Caption,
                Image = source.Image,
                Transition = i == 0 ? Scenes.SceneTransitions.None : source.Transition,
            });
            frame += count;
        }

        input.TotalFrames = frame;
        input.DurationSeconds = Math.Round(frame / (double)fps, 3);
        return input;
    }

    /// <summary>
    /// Gives the scenes of <paramref name="input"/> new lengths in frames (0.1.45: scene changes moved onto the music's beats), in place: every
    /// scene's start frame, start and length in seconds, and the video's frames and length follow. A scene keeps at least one frame.
    /// </summary>
    public static void Retime(RenderInput input, IReadOnlyList<int> frames)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(frames);
        if (frames.Count != input.Scenes.Count)
        {
            throw new ArgumentException("One length per scene is needed.", nameof(frames));
        }

        var frame = 0;
        for (var i = 0; i < input.Scenes.Count; i++)
        {
            var scene = input.Scenes[i];
            var count = Math.Max(1, frames[i]);
            scene.StartFrame = frame;
            scene.FrameCount = count;
            scene.StartSeconds = Math.Round(frame / (double)input.Fps, 3);
            scene.DurationSeconds = Math.Round(count / (double)input.Fps, 3);
            frame += count;
        }

        input.TotalFrames = frame;
        input.DurationSeconds = Math.Round(frame / (double)input.Fps, 3);
    }

    /// <summary>
    /// What the engine (and the video code prompt) gets: <paramref name="input"/> itself with subtitles on; with subtitles off a copy whose
    /// captions are empty, so the generated code has no narration text it could draw (16 Nov 2026: with subtitles off the code drew the
    /// narration on screen). The source input, the .srt and the narration file keep the real captions.
    /// </summary>
    public static RenderInput ForEngine(RenderInput input, bool subtitles)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (subtitles)
        {
            return input;
        }

        var copy = FromJson(ToJson(input)) ?? throw new InvalidOperationException("The render input could not be copied.");
        foreach (var scene in copy.Scenes)
        {
            scene.Caption = string.Empty;
        }

        return copy;
    }

    /// <summary>Indented JSON for <c>input.json</c>.</summary>
    public static string ToJson(RenderInput input) => JsonSerializer.Serialize(input, Info(FileJson));

    /// <summary>Reads <c>input.json</c>; <c>null</c> when it is not valid.</summary>
    public static RenderInput? FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize(json, Info(FileJson));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// JSON for a <c>&lt;script&gt;</c> block of an HTML page: <c>&lt;</c>, <c>&gt;</c>, <c>&amp;</c>, quotes and non-ASCII escaped, so a
    /// <c>&lt;/script&gt;</c> inside a text can never leave the script block (text stays data).
    /// </summary>
    public static string ToHtmlSafeJson(RenderInput input) => JsonSerializer.Serialize(input, Info(HtmlJson));

    /// <summary>The source-generated contract of <see cref="RenderInput"/> under <paramref name="options"/> (no reflection).</summary>
    private static JsonTypeInfo<RenderInput> Info(JsonSerializerOptions options) => (JsonTypeInfo<RenderInput>)options.GetTypeInfo(typeof(RenderInput));

    /// <summary>
    /// The starts of the scenes that begin with a soft transition (ffmpeg fades through black there at the mux). 0.1.88: moved here from the
    /// video assembler (the mux and the motion check read it).
    /// </summary>
    public static IReadOnlyList<long> Fades(RenderInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.Scenes.Where(s => s.Number > 1 && s.Transition == Scenes.SceneTransitions.Fade).Select(s => (long)Math.Round(s.StartSeconds * 1000)).ToList();
    }
}
