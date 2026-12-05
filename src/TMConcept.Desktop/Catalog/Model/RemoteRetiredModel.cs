namespace TMConcept.Desktop.Catalog;

/// <summary>
/// A model its provider retired (plan 0.1.95): a model of a provider the app knows, built in or added, that no list offers any more; a step
/// whose saved model it is says so and asks for a new one.
/// </summary>
public sealed class RemoteRetiredModel : IRemoteRetiredModel
{
    /// <summary>Provider code.</summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>The provider's model id.</summary>
    public string Id { get; set; } = string.Empty;
}
