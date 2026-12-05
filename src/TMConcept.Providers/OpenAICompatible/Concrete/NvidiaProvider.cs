using Microsoft.Extensions.Logging;
using TMConcept.Core.Keys;
using TMConcept.Core.Models;
using TMConcept.Providers.Common;

namespace TMConcept.Providers.OpenAICompatible;

/// <summary>
/// NVIDIA's API (build.nvidia.com, plan 0.1.96): OpenAI's chat at <c>integrate.api.nvidia.com/v1</c> with the user's own <c>nvapi-</c> key.
/// It lists the models the key can call (<c>GET /v1/models</c> through <see cref="IModelListReader"/>, read when the key is saved and on "Refresh models"); what is known of a model
/// and how an unknown one is offered is data (<c>Catalogs/nvidia.json</c>), its trial terms are a terms class chosen by the catalog's
/// <c>terms</c> code. The trial allows 40 requests a minute: a 429 says so (<see cref="RateCode"/>). The hosted functions put their request id
/// in <c>nvcf-reqid</c> and answer errors as RFC 9457 problems (<see cref="NvidiaErrorReader"/>). Asks for <c>json_object</c>: the models of
/// the list come from many makers and not all of them take a JSON schema.
/// </summary>
public sealed class NvidiaProvider(IProviderHttp http, IModelListReader lists, ILogger<NvidiaProvider> logger) : OpenAICompatibleProviderBase(http, logger),
    IAccountModelSource
{
    /// <summary>The provider code.</summary>
    public const string ProviderCode = "nvidia";

    private static readonly IProviderErrorReader OwnErrors = new NvidiaErrorReader();

    /// <inheritdoc />
    public override string Code => ProviderCode;

    /// <inheritdoc />
    public override string Name => "NVIDIA API (build.nvidia.com)";

    /// <inheritdoc />
    public override Uri Address { get; } = new("https://integrate.api.nvidia.com/v1/");

    /// <inheritdoc />
    public override Uri KeyPage { get; } = new("https://build.nvidia.com/settings/api-keys");

    /// <inheritdoc />
    public override IReadOnlyList<string> RequestIdHeaders { get; } = ["nvcf-reqid", .. ProviderHeaders.RequestIdDefaults];

    /// <inheritdoc />
    public override IProviderErrorReader Errors => OwnErrors;

    /// <inheritdoc />
    public override string RateCode => "rate.nvidia";

    /// <inheritdoc />
    public override bool JsonSchemaFormat => false;

    /// <inheritdoc />
    string IAccountListSource<string>.Provider => Code;

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> FetchAsync(ApiKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        return lists.ReadIdsAsync(new Uri(Address, "models"), key.Secret, Call(), static _ => true, cancellationToken);
    }
}
