using Microsoft.Extensions.Logging;
using TMConcept.Core.References;
using TMConcept.Core.Styles;

namespace TMConcept.Core.Channels;

/// <summary>
/// The template draft of "Kanaldan esinlen" (0.1.53, rule 4: a template itself never changes): always a NEW template ("&lt;channel&gt; esinli")
/// with the narration tempo the merged tempo profile of the channel's samples suggests (the nearest preset; a reference video itself is
/// the profile's choice on the video page since 0.1.54, never the template's) and the defaults of a new template (drawn by the app; the look with its finishing layer is the profile's choice on the video page). It is added only while there are
/// fewer than <see cref="VideoStyleLimits.Max"/> templates (rule 20); an existing template is never touched, also when an id would clash.
/// </summary>
public sealed class ChannelTemplateCreator(IVideoStyleStore store, TimeProvider clock, IReferenceTempoMapper references, ILogger<ChannelTemplateCreator> logger)
    : IChannelTemplateCreator
{
    /// <inheritdoc />
    public Speech.NarrationTempo TempoOf(ReferenceTempoProfile tempo)
    {
        ArgumentNullException.ThrowIfNull(tempo);
        return references.Suggest(tempo).Tempo;
    }

    /// <inheritdoc />
    public VideoStyle Draft(string name, ReferenceTempoProfile tempo, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(tempo);
        var trimmed = (name ?? string.Empty).Trim();
        return new VideoStyle
        {
            Name = trimmed.Length <= VideoStyleLimits.NameMax ? trimmed : trimmed[..VideoStyleLimits.NameMax].TrimEnd(),
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Production = { Drawer = SceneDrawer.App, Tempo = TempoOf(tempo) },
        };
    }

    /// <inheritdoc />
    public async Task<bool> HasRoomAsync(CancellationToken cancellationToken) =>
        (await store.ListAsync(cancellationToken).ConfigureAwait(false)).Count < VideoStyleLimits.Max;

    /// <inheritdoc />
    public async Task<ChannelTemplateOutcome> CreateAsync(VideoStyle draft, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(draft);
        var existing = await store.ListAsync(cancellationToken).ConfigureAwait(false);
        if (existing.Count >= VideoStyleLimits.Max)
        {
            logger.LogInformation("The channel's template draft was not added: the limit of {Max} templates is reached", VideoStyleLimits.Max);
            return ChannelTemplateOutcome.LimitReached;
        }

        var style = VideoStyleRules.Copy(draft);
        if (existing.Any(s => s.Id == style.Id))
        {
            style.Id = Guid.NewGuid();
        }

        style.CreatedAtUtc = style.UpdatedAtUtc = clock.GetUtcNow();
        try
        {
            await store.SaveAsync(style, cancellationToken).ConfigureAwait(false);
        }
        catch (VideoStyleLimitException ex)
        {
            logger.LogInformation(ex, "The channel's template draft was not added: the limit was reached meanwhile");
            return ChannelTemplateOutcome.LimitReached;
        }

        draft.Id = style.Id;
        logger.LogInformation("The channel's template draft was added as a new template ({Tempo})", style.Production.Tempo);
        return ChannelTemplateOutcome.Created;
    }
}
