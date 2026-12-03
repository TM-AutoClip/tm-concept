using TMConcept.Core.Models;
using TMConcept.Core.Music;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Localization;

namespace TMConcept.Desktop.Music;

/// <inheritdoc cref="IMusicChoiceText" />
public sealed class MusicChoiceText(IAppText text, IModelOptionFactory options, IMusicCleaning cleaning) : IMusicChoiceText
{
    /// <inheritdoc />
    public string ModelLabel(CatalogModel model, bool ready, LocalMusicCard card)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(card);
        if (model.Origin != ModelOrigin.Local)
        {
            return model.MusicUsdPerPiece > 0
                ? text.Format("styles.music.generate.price.piece", model.Name, text.Usd(model.MusicUsdPerPiece))
                : text.Format("styles.music.generate.price.minute", model.Name, text.Usd(model.MusicUsdPerMinute));
        }

        // Like every other model list: a model not installed yet is chosen as it is and installed (after one confirmation) when it starts. Then
        // the one look of every model list (S3, B9): a card model's class with "this card cannot run it" / "tight" / "NVIDIA only" / "not
        // verified on Linux", and the licence badge (orange for non-commercial, rule 19; asked once before the first use).
        return model.Name + (ready ? string.Empty : " · " + text["models.not_installed"]) + options.Look(model, new HardwareSnapshot(Music: card)).Note;
    }

    /// <inheritdoc />
    public string CardWarning(CatalogModel? model, LocalMusicCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        if (model is null || !model.NeedsCard)
        {
            return string.Empty;
        }

        // Never a block (rule 19): the model is offered and tried; only said.
        return string.Join(" ", new[]
        {
            card.NvidiaOnly ? text["styles.music.generate.nvidia_warning"] : string.Empty,
            card.TooBig(model) ? text.Format("styles.music.generate.too_big", model.MinVideoMemoryGb, (int)card.Tier) : string.Empty,
            // 0.1.60, K13: its class is exactly the card's class; Windows and the open programs keep part of the card, so it is said in yellow.
            card.Tight(model) ? text.Format("styles.music.generate.tight", (int)card.Tier) : string.Empty,
            card.Linux ? text["styles.music.generate.linux"] : string.Empty,
        }.Where(p => p.Length > 0));
    }

    /// <inheritdoc />
    public string PieceDetail(MyMusicEntry entry, bool full)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var parts = new List<string> { entry.Generated ? text.Format("music.mine.generated", entry.Model) : text["music.mine.file"] };
        if (entry.VideoId is not null && entry.VideoTitle.Length > 0)
        {
            // Music 3: a piece a video made names its video (the video page's list finds it by the video's title too).
            parts.Add(text.Format("music.mine.video", entry.VideoTitle));
        }

        if (entry.Cleaner.Length > 0)
        {
            // Music 5: a cleaned copy names its cleaner (its original stays in the list). Review of music 5: by the cleaner's own name
            // (IMusicCleaner.NameKey, the contract), the stored key when the app no longer has that cleaner.
            var cleaner = cleaning.Cleaners.FirstOrDefault(c => string.Equals(c.Key, entry.Cleaner, StringComparison.Ordinal));
            parts.Add(text.Format("music.mine.cleaned", cleaner is null ? entry.Cleaner : text[cleaner.NameKey]));
        }

        if (entry.Track.DurationSeconds > 0)
        {
            parts.Add(TimeSpan.FromSeconds(entry.Track.DurationSeconds).ToString(@"m\:ss", text.Culture));
        }

        if (!full)
        {
            return string.Join(" · ", parts);
        }

        if (entry.Track.Bpm > 0)
        {
            parts.Add(entry.Track.Bpm.ToString(text.Culture) + " BPM");
        }

        if (entry.Usd > 0)
        {
            parts.Add(text.Usd(entry.Usd));
        }

        if (entry.Prompt.Length > 0)
        {
            parts.Add("“" + entry.Prompt + "”");
        }

        return string.Join(" · ", parts);
    }
}
