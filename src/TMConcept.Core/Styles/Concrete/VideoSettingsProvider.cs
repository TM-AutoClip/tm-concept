using System.Text.Json;
using Microsoft.Extensions.Logging;
using TMConcept.Core.Render;

namespace TMConcept.Core.Styles;

/// <summary>
/// <see cref="IVideoSettingsProvider"/> over every <see cref="IVideoChoiceSource"/> of DI, asked in their order. It knows no choice by name:
/// a new choice (main music, effects, transitions) is a new source.
/// </summary>
public sealed class VideoSettingsProvider(IEnumerable<IVideoChoiceSource> sources, ILogger<VideoSettingsProvider> logger) : IVideoSettingsProvider
{
    private readonly IReadOnlyList<IVideoChoiceSource> _sources = sources.OrderBy(s => s.Order).ToList();

    /// <inheritdoc />
    public async Task<VideoSettingsOutcome> ForRunAsync(Profiles.ChoiceScope scope, CancellationToken cancellationToken)
    {
        var builder = new VideoSettingsBuilder();
        foreach (var source in _sources)
        {
            await source.ReadAsync(scope, builder, cancellationToken).ConfigureAwait(false);
        }

        return builder.Build();
    }

    /// <inheritdoc />
    public VideoSettingsOutcome Preview()
    {
        var builder = new VideoSettingsBuilder();
        foreach (var source in _sources)
        {
            source.ApplyCurrent(builder);
        }

        return builder.Build();
    }

    /// <inheritdoc />
    public Videos.VideoOptions ForVersion(Videos.VideoRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        try
        {
            return JsonSerializer.Deserialize(record.SettingsJson, CoreJsonContext.Default.VideoOptions) ?? new Videos.VideoOptions();
        }
        catch (JsonException ex)
        {
            // Never silent (S1): a damaged record would otherwise be made again like a video made before templates, without a trace.
            logger.LogWarning(ex, "The settings of video {Id} cannot be read; a new version of it uses the defaults", record.Id);
            return new Videos.VideoOptions();
        }
    }
}
