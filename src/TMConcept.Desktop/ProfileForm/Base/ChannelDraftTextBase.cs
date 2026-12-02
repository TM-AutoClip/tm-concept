using TMConcept.Core.Channels;
using TMConcept.Core.Profiles;
using TMConcept.Core.References;
using TMConcept.Core.Speech;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.ProfileForm;

/// <summary>
/// The draft's words (<see cref="IChannelDraftText"/>) from the language file; a subclass names the key of a format (the frame shape's own key,
/// §36: no ternary on the format).
/// </summary>
public abstract class ChannelDraftTextBase(IAppText text) : IChannelDraftText
{
    /// <summary>The interface texts.</summary>
    protected IAppText Text { get; } = text;

    /// <inheritdoc />
    public string ChannelName(ChannelInspiration inspiration)
    {
        ArgumentNullException.ThrowIfNull(inspiration);
        return inspiration.Listing.Name.Length > 0 ? inspiration.Listing.Name : Text["inspire.unnamed"];
    }

    /// <inheritdoc />
    public string ProfileName(string channel) => Cut(Text.Format("inspire.profile.name", channel), ProfileLimits.NameMax);

    /// <inheritdoc />
    public string TemplateName(string channel) => Cut(Text.Format("inspire.template.name", channel), Core.Styles.VideoStyleLimits.NameMax);

    /// <inheritdoc />
    public string Numbers(ChannelInspiration inspiration)
    {
        ArgumentNullException.ThrowIfNull(inspiration);
        var facts = inspiration.Facts;
        var c = Text.Culture;
        var lines = new List<string> { Text["inspire.draft.intro"] };
        if (facts.Format is { } format)
        {
            lines.Add(Text["inspire.draft." + FormatKey(format)]);
        }

        if (facts.TargetSeconds is { } seconds)
        {
            lines.Add(Text.Format("inspire.draft.seconds", seconds.ToString(c)));
        }

        if (inspiration.Tempo is { } tempo)
        {
            lines.Add(Text.Format("inspire.draft.tempo", tempo.CutsPer10Seconds.ToString("0.#", c), Math.Round(tempo.CameraShare * 100).ToString("0", c)));
        }

        lines.Add(Text["inspire.draft.todo"]);
        return string.Join("\n", lines);
    }

    /// <inheritdoc />
    public IReadOnlyList<string> Notes(ChannelInspiration inspiration, bool fetchPhoto)
    {
        ArgumentNullException.ThrowIfNull(inspiration);
        var facts = inspiration.Facts;
        var notes = new List<string>
        {
            Text.Format("inspire.note.listed", inspiration.Listing.Videos.Count),
            inspiration.Failed > 0
                ? Text.Format("inspire.note.measured_failed", inspiration.Measured, inspiration.Measured + inspiration.Failed, inspiration.Failed)
                : Text.Format("inspire.note.measured", inspiration.Measured),
        };
        if (facts.Language is null)
        {
            notes.Add(Text["inspire.note.language"]);
        }

        if (facts.Format is null)
        {
            notes.Add(Text["inspire.note.format"]);
        }

        if (facts.TargetSeconds is null)
        {
            notes.Add(Text["inspire.note.seconds"]);
        }

        if (fetchPhoto && inspiration.PhotoFile is null)
        {
            notes.Add(Text["inspire.note.no_photo"]);
        }

        return notes;
    }

    /// <inheritdoc />
    public string TemplateSummary(ReferenceTempoProfile tempo, NarrationTempo suggested)
    {
        ArgumentNullException.ThrowIfNull(tempo);
        return Text.Format("inspire.template.summary", Text["style.tempo." + suggested.ToString().ToLowerInvariant()],
            tempo.CutsPer10Seconds.ToString("0.#", Text.Culture), Math.Round(tempo.CameraShare * 100).ToString("0", Text.Culture));
    }

    /// <inheritdoc />
    public string Step(ChannelProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        return progress.Stage == ChannelStages.Sample
            ? Text.Format("inspire.stage.sample", progress.Index, progress.Count)
            : Text["inspire.stage." + progress.Stage];
    }

    /// <summary>The key part of a format's draft line (inspire.draft.vertical / .horizontal).</summary>
    protected abstract string FormatKey(VideoFormat format);

    private static string Cut(string value, int max) => value.Length <= max ? value : value[..max].TrimEnd();
}
