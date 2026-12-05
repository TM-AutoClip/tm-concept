using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Models;

namespace TMConcept.Core.Security;

/// <summary>
/// The app's <see cref="IPersonImageGuard"/>: the model's terms decide when it has a terms class (<see cref="IModelTermsCatalog"/>: NVIDIA's
/// trial = never); otherwise a free-tier model asks each time and any other model gets the photo. No branch on a provider's name: a new kind
/// of terms is a new <see cref="IModelTerms"/> class.
/// </summary>
public sealed class PersonImageGuard(IChatClientFactory inner, IModelTermsCatalog terms, ILogger<PersonImageGuard> logger)
    : PersonImageGuardBase(inner, logger)
{
    /// <inheritdoc />
    public override PersonImageRule RuleFor(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return terms.Of(model)?.PersonImages ?? (model.FreeTier ? PersonImageRule.AskEachTime : PersonImageRule.Send);
    }
}
