using TMConcept.Core.Chat;
using TMConcept.Core.Models;

namespace TMConcept.Core.Security;

/// <summary>
/// The one wrapper in front of every chat client of the app (plan 0.1.95): a request that carries a person photo
/// (<see cref="ImageRole.Person"/>) reaches the model only when <see cref="RuleFor"/> allows it. A free-tier model gets none by default
/// (the user may say "send anyway" for one call, <see cref="ChatRequest.SendPersonImagesAnyway"/>); a model whose terms forbid it never
/// gets one. A refused call throws <see cref="PersonImageBlockedException"/> before anything is sent or paid. The app's
/// <see cref="IChatClientFactory"/> is this guard (an architecture test checks it), so no image reaches a provider around it.
/// </summary>
public interface IPersonImageGuard : IChatClientFactory
{
    /// <summary>What happens to a person photo sent to <paramref name="model"/>.</summary>
    PersonImageRule RuleFor(CatalogModel model);
}
