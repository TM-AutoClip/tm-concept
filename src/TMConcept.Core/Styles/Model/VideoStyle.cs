namespace TMConcept.Core.Styles;

/// <summary>
/// A template ("Şablon" in the interface; the code says VideoStyle because "template" already means <see cref="Templates.ChannelTemplate"/>):
/// a name with the channel's identity (<see cref="Identity"/>: subtitles, titles, font, palette, closing) and how its videos are produced
/// (<see cref="Production"/>: drawer, tempo, quality, plan review) — S1, 28 Nov 2026, B1 of the code layout report: the two parts are their
/// own classes, and the look (drawing style, motion, finishing) and the music and reference are not the template's at all: they are the
/// profile's choices of the video page (<see cref="VideoLook"/>, <see cref="VideoMedia"/>). Templates saved before 0.1.63 were removed by
/// the <c>Version0163</c> step (the developer's decision: the template data starts again). Templates are a global list (at most
/// <see cref="VideoStyleLimits.Max"/>) in the encrypted database (<see cref="IVideoStyleStore"/>); each profile chooses one
/// (<see cref="TemplateChoice"/>). When a queued video starts, a copy goes into its frozen settings (<see cref="VideoSettings"/>,
/// <see cref="IVideoSettingsProvider"/>); later edits change only the next video. The settings are enforced by the app (overlays it draws,
/// fonts it copies, colour tokens, the style check), not only asked for in the prompt. Enums are stored as numbers; the palette and font are
/// ids so a removed one falls back to the default (<see cref="IStyleResolver"/>).
/// </summary>
public sealed class VideoStyle : IVideoStyle
{
    /// <summary>Id.</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Name the user gives it (at most <see cref="VideoStyleLimits.NameMax"/> characters).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The channel's identity.</summary>
    public TemplateIdentity Identity { get; set; } = new();

    /// <summary>How the videos are produced.</summary>
    public ProductionSettings Production { get; set; } = new();

    /// <summary>Created (UTC).</summary>
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Last change (UTC).</summary>
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
