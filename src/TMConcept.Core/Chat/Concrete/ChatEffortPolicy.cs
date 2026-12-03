using TMConcept.Core.Models;

namespace TMConcept.Core.Chat;

/// <inheritdoc cref="IChatEffortPolicy" />
public sealed class ChatEffortPolicy : IChatEffortPolicy
{
    /// <summary>The effort of a cheap call when the model has it (8 Nov 2026: Haiku 5.5 at effort high was cut before writing a topic).</summary>
    public const string Low = "low";

    /// <summary>Effort levels from the cheapest up (a model's own list may hold only some of them).</summary>
    private static readonly string[] Order = ["minimal", "low", "medium", "high", "xhigh", "max"];

    /// <inheritdoc />
    public string Cheap(CatalogModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (model.Efforts.Contains(Low))
        {
            return Low;
        }

        return Order.FirstOrDefault(model.Efforts.Contains) ?? string.Empty;
    }
}
