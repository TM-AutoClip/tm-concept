using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Concepts;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;

namespace TMConcept.Desktop.Concepts;

/// <inheritdoc cref="IConceptTextSave" />
public sealed class ConceptTextSave(IConceptStore concepts, IConceptEditor editor, IConceptEditChecks checks, IActivityLog activity, IAppText text,
    ILogger<ConceptTextSave> logger) : ConceptTextSaveBase
{
    /// <inheritdoc />
    protected override async Task<(string? Error, string Notice)> SaveAsync(ConceptCardViewModel card, string title, string summary, string content,
        bool retitled, Profile? profile, IReadOnlyCollection<string> wishes)
    {
        try
        {
            if (retitled)
            {
                await concepts.UpdateTextAsync(card.Id, title, summary, content, CancellationToken.None).ConfigureAwait(true);
            }
            else
            {
                await concepts.UpdateContentAsync(card.Id, content, CancellationToken.None).ConfigureAwait(true);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A locked database or a full disk: the editor stays open with the text, the reason is shown under it.
            logger.LogError(ex, "Saving the edited concept text failed");
            return (text.Format("error.generic", ex.Message), string.Empty);
        }

        card.ShowContent(content);
        card.Concept.Content = content;
        var notice = string.Empty;
        if (retitled)
        {
            // The word check looks for a look-alike among the profile's other concepts (only a note).
            card.Retitle(title, summary);
            notice = profile is { } owner ? await checks.LookAlikeAsync(owner, card, title, summary).ConfigureAwait(true) : string.Empty;
            if (notice.Length > 0)
            {
                activity.Add(ActivityLevel.Warning, notice);
            }
        }

        activity.Add(ActivityLevel.Info, text.Format("concepts.edit.saved", card.Title), text.Format("concepts.edit.saved", ActivityPlaceholders.Title));

        // The AI edits behind the saved text: their instructions become the profile's wishes for the next concepts.
        foreach (var wish in wishes)
        {
            await editor.KeepWishAsync(card.Concept.ProfileId, wish).ConfigureAwait(true);
        }

        return (null, notice);
    }
}
