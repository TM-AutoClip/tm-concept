using Microsoft.Extensions.Logging;
using TMConcept.Core.Activity;
using TMConcept.Core.Models;
using TMConcept.Core.Profiles;
using TMConcept.Desktop.Catalog;
using TMConcept.Desktop.Localization;
using TMConcept.Desktop.ViewModels;
using TMConcept.Providers.Catalog;

namespace TMConcept.Desktop.Pickers;

/// <inheritdoc cref="ISavedChoiceMatcher" />
public sealed class SavedChoiceMatcher(IModelCatalog catalog, IStepChoiceCodec codec, IAppText text, IContentLanguageProvider languages,
    ILogger<SavedChoiceMatcher> logger, IModelRetirement retirement, IAccountModelList accountLists, IAccountCatalogModels accountModels)
    : SavedChoiceMatcherBase
{
    /// <inheritdoc />
    protected override StepOption NotOffered(StepModelRowViewModel row, StepModelChoice choice, string language, out bool stale)
    {
        stale = true;
        if (row.IsVoiceStep && row.Options.FirstOrDefault(o => o.Model is { } m && m.Provider + "/" + m.Id == languages.Of(language).VoiceModel) is { } fallback)
        {
            // A voice that does not speak the profile's language (the language was changed): the language's default voice instead, said on
            // the step and saved at the next prepare, so a process never uses the old choice.
            var old = catalog.All.FirstOrDefault(m => m.Provider == choice.Provider && m.Id == choice.Model)?.Name ?? choice.Model;
            logger.LogWarning("The saved voice {Provider}/{Model} does not speak {Language}; the default voice {Default} is shown", choice.Provider, choice.Model,
                language, fallback.Model!.Id);
            row.Fallback = text.Format("speech.fallback.language", old, OutputLanguages.NameIn(language, text.Language), fallback.Model.Name);
            return fallback;
        }

        // Never replaced on its own (0.1.17): the saved model stays chosen, shown as unavailable with the reason, and is saved back unchanged.
        stale = false;
        var known = catalog.All.FirstOrDefault(m => m.Provider == choice.Provider && m.Id == choice.Model);
        // A model of the app that the key's model list leaves out (plan 0.1.96): the catalog still finds it, the account list hides it.
        var hidden = known is null && catalog.Find(choice.Provider, choice.Model) is { } found && !accountModels.Offered(found, accountLists.Lists)
            ? found
            : null;
        // A model its provider retired (plan 0.1.95): said as removed, with "choose a new model"; never switched silently.
        var reason = text[known is not null && retirement.IsRetired(known)
            ? "models.unavailable.retired"
            : hidden is not null
                ? "models.unavailable.account"
                : ModelOriginLooks.Of(new ProviderCode(choice.Provider).Origin).UnavailableKey
                    ?? (known is not null ? "models.unavailable.language" : "models.unavailable.catalog")];
        var unavailable = new StepOption(StepOptionKind.Unavailable, null, text.Format("models.unavailable.label", (known ?? hidden)?.Name ?? choice.Model),
            codec.Clone(choice));
        row.Options.Insert(1, unavailable);
        row.Unavailable = reason;
        // The row says why in the user's language (row.Unavailable): the activity panel does not get this English line too (group audit
        // "sağlayıcılar": a retired model put it there on every page load).
        logger.LogWarning(LogEvents.OnScreen, "The saved model {Provider}/{Model} of the step {Step} is not offered now; it stays chosen and is shown as unavailable", choice.Provider,
            choice.Model, row.Step.Code);
        return unavailable;
    }
}
