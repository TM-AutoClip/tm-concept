using Microsoft.Extensions.Logging;
using TMConcept.Core.Chat;
using TMConcept.Core.Models;

namespace TMConcept.Core.Security;

/// <summary>
/// The wrapping of <see cref="IPersonImageGuard"/>: every client the inner factory makes is checked before each call; a subclass says the
/// rule of a model (<see cref="RuleFor"/>). A request without a person photo passes untouched.
/// </summary>
public abstract class PersonImageGuardBase(IChatClientFactory inner, ILogger logger) : IPersonImageGuard
{
    /// <inheritdoc />
    public IChatClient Create(CatalogModel model, string apiKey) => new Guarded(inner.Create(model, apiKey), this);

    /// <inheritdoc />
    public abstract PersonImageRule RuleFor(CatalogModel model);

    /// <summary>Throws <see cref="PersonImageBlockedException"/> when <paramref name="request"/> may not go to <paramref name="model"/>.</summary>
    private void Check(CatalogModel model, ChatRequest request)
    {
        var people = request.Images?.Count(i => i.Role == ImageRole.Person) ?? 0;
        if (people == 0)
        {
            return;
        }

        var rule = RuleFor(model);
        switch (rule)
        {
            case PersonImageRule.Send:
                return;
            case PersonImageRule.AskEachTime when request.SendPersonImagesAnyway:
                // The user's own "send anyway" for this one call (a free-tier model whose terms allow it).
                logger.LogWarning("{Count} person photo(s) sent to the free-tier model {Provider}/{Model} because the user said to send them anyway",
                    people, model.Provider, model.Id);
                return;
            default:
                logger.LogWarning("{Count} person photo(s) not sent to {Provider}/{Model} ({Rule}); nothing was sent", people, model.Provider, model.Id, rule);
                throw new PersonImageBlockedException($"A person photo is not sent to {model.Provider}/{model.Id} ({rule}).")
                {
                    Provider = model.Provider,
                    ModelId = model.Id,
                    CanSendAnyway = rule == PersonImageRule.AskEachTime,
                };
        }
    }

    private sealed class Guarded(IChatClient inner, PersonImageGuardBase guard) : IChatClient
    {
        public CatalogModel Model => inner.Model;

        public Task<ChatResponse> SendAsync(ChatRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            guard.Check(inner.Model, request);
            return inner.SendAsync(request, cancellationToken);
        }
    }
}
