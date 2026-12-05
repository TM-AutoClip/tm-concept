using System.Text.Json.Serialization;

namespace TMConcept.Core.Models;

/// <summary>
/// How a provider's catalog file offers a model its key lists but the file does not describe (plan 0.1.96, <c>"accountModels"</c> of
/// <c>Catalogs/nvidia.json</c>): the facts of such a model are data, never code. Only a free provider has one (no price is known for an
/// unknown model, so it must cost nothing: <see cref="FreeTier"/> is required).
/// </summary>
public sealed class AccountModelTemplate : IAccountModelTemplate
{
    /// <summary>What such a model is offered for (a plain chat model: no schema, no pictures, as nothing more is known).</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<ModelCapability>))]
    public ModelCapability Capabilities { get; set; }

    /// <summary>The provider's terms code for such a model (<see cref="CatalogModel.Terms"/>).</summary>
    public string Terms { get; set; } = string.Empty;

    /// <summary>Such a model is free (a trial): it costs 0 and a person photo is not sent to it by default.</summary>
    public bool FreeTier { get; set; }

    /// <summary>Written after the id as the model's name (" (NVIDIA)").</summary>
    public string NameSuffix { get; set; } = string.Empty;

    /// <summary>
    /// Parts of an id that mark a model which is not for chat (embedding, reranking, safety and picture models of the same list); such ids
    /// are not offered. Compared without case.
    /// </summary>
    public List<string> Skip { get; set; } = [];

    /// <summary>
    /// The list only adds models (plan 0.1.97, OpenRouter's free models): it is not what the key can reach, so a built-in model missing from it
    /// stays offered. False (NVIDIA): the list is the key's own, and a built-in model missing from it is not offered.
    /// </summary>
    public bool AddOnly { get; set; }
}
